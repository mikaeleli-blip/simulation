# Review: population, resources, settlements, founding (Dec 2026)

Independent review of the four design documents against `README.md` (the authority) and the code that exists
(`CropModel.cs`, `WeatherModel.cs`, `Travel.cs`). The fixes listed below have been applied in the four documents;
`culture.md`, `language.md` and `religion.md` were not reviewed or edited.

## Verdict (plain language)

**Yes: after the fixes, the four documents describe one coherent design that can be built and fits a home PC.**
They were written well and mostly agreed on the big picture: cohorts per settlement, land as the brake on growth,
the weather model's harvests driving food, towns as markets, nomads as rare mobile settlements. The problems were
the usual ones of parallel writing: placeholders that the owning doc had since fixed (food need, seed, land per
household), the same rule written twice with different numbers (urban deaths, soil, clearing costs, harvest
labour, the daily food ledger, the land ledger), and a handful of calls to things nobody defined
(`HouseholdCapacity`, `Openings`, `Sanitation`, the Year-1 village kit).

One problem was real design, not bookkeeping: **with the Year-1 placement as written, no town could form for
150+ years**, because villages in the start "cores" were too thin on the ground to pass the market test. That
broke the owner's "first towns after a generation or two". The fix gives each core a small **dense heart**
(~2,500–3,000 people within 15 km); the rest of the start is unchanged. The owner should confirm it (open
question 1). The other open questions are the owner's choices that the designers already asked about, plus three
small additions to the weather and travel code.

---

## 1. Issues found and decisions

"Pop" = `population.md`, "Res" = `resources.md`, "Set" = `settlements.md`, "Fnd" = `founding.md`.

### 1.1 Numbers that disagreed

| # | Issue | Docs | Decision (canonical) | Fixed in |
|---|---|---|---|---|
| 1 | Household size 5 (Set, Res, Fnd) vs ≈ 4.7 computed from cohorts (Pop) | all | Pop's computed mean, ≈ 4.7 rural; never hard-code 5. Founding-party households are ≈ 3.9 people (young couples) | Set §3.2, §6.2; Res summary; Pop §5; Fnd §5.1 |
| 2 | Food need 250 kg/yr, 2,250 kcal (Set placeholder) vs 242 kg, 2,190 kcal (Pop) | Set, Pop | 242 kg GE/person/yr, 1.15 t per household | Set §3.2, §6.2, §12 |
| 3 | Seed 0.17 t/ha (Set), 135 / 150–180 kg (Pop), 150–200 (Fnd) vs per-crop rates (Res) | all | Res §4.2: wheat 160, rye 150, barley 200, oats 200, pulses 180, millet 15, rice 80 kg/ha | Set §3.2; Pop §6.2; Fnd §5.2 |
| 4 | Net grain per arable ha 0.32–0.42 t (Set) vs 0.35 t (Res) | Set, Res | Res `Farming.NetKcalPerArableHa`, ≈ 0.35 t (three-field, temperate forest soil) | Set §3.2, §4.3; city supply table §6.2 recomputed (10k city: ~34,000 ha, ~27,000 rural people, ~17 km) |
| 5 | Land per household: 15–18 / 8 ha (Set) vs 6 ha arable, 12 ha total (Res) vs 7–10 ha harvest limit (Pop) vs "~10 ha arable" (Fnd) | all | Res's **middling** holding (6 ha arable incl. fallow, 12 ha total, temperate) is the unit of `HouseholdCapacity` (L = 1). Set's "squeezed" (4–5 arable) and "comfortable" (8–10) budgets bracket it | Set §3.2; Res key numbers; Pop §7.3; Fnd §3.3, §6.2 |
| 6 | Harvest labour 13 / 8 wd/ha and a 28-day window (Pop) vs reap + bind 6, cart 2 and a 20-day window (Res) | Pop, Res | Res owns labour demand (recipes) and is better sourced (13th-c. *Husbandry*): winter grain 8 wd/ha, spring grain 6, window 20 days per field, then 1 %/day loss. A household reaps ≈ 5.6 ha winter or ≈ 7.5 ha spring grain per window (Pop's "≈ 5 ha" conclusion survives) | Pop summary, key table, §7.3, §16; Res key table, §4.2, §9 |
| 7 | Threshing 80 kg/day (Pop) vs 150 kg/day (Res) | Pop, Res | Res 150 (Pop notes the lower reading); off-peak, so it limits nothing | Pop §7.3 |
| 8 | Urban mortality: `UrbanHealth` 1.0–1.35 (Set) vs `UrbanMult` 1.0–1.75 by size (Pop) | Set, Pop | Pop owns deaths: its size curve is the only rule. Set supplies only `Sanitation` (−0.3 … 1: well +0.15, walled and crowded −0.15) | Set §5.4, §6.3, §9.2, §11; Pop §3.4 |
| 9 | City of 20,000 needs ~140 immigrants/yr (Set) vs Pop's curve (≈ −0.9 %/yr → ~180) | Set, Pop | ~180 | Set §6.3 |
| 10 | Nomad grain share 40 % (Pop) vs 25 % / 300 kg per household (Res) | Pop, Res | Res owns diets: steppe ~25 % grain, desert ~40 % grain + dates, hunters ~25 % grain + gathered | Pop §10 |
| 11 | Nomad herd 15–20 SU/person (Fnd) vs 30 SU/person (Res) | Fnd, Res | Res: ≈ 30 SU/person (viable ≥ 10, rich ≥ 60) | Fnd §8.2 |
| 12 | Nomad density 1–3/km² (Res) vs 0.3–0.6/km² (Fnd) | Res, Fnd | Both kept with their meaning stated: Res = full stocking of good pasture; Fnd = whole-range average (sizes ranges) | Res §4.4 |
| 13 | Camp size 5–500 (Set) vs clans 100–2,000 (Fnd, Pop) | Set, Fnd | One clan record up to ~2,000; hordes are several records sharing a `ClanId` | Set §2 |
| 14 | Nomad share of people 1–3 % (Set) vs 2–5 % (Fnd) | Set, Fnd | 2–5 % early (Fnd), 1–3 % at maturity (Set) | Set §2.1 |
| 15 | Hamlet = 1–14 households (Set) vs Year-1 "villages" of 6–40, median 15 (Fnd) | Set, Fnd | Every Year-1 place gets a `Shrine`; tier by Set's rule (≥ 15 households → Village, else Hamlet). About half the places, a third of the people, start as Hamlets | Fnd summary, §3.3 |
| 16 | Pioneer → Village at "≈ 10+ households" (Fnd) vs ≥ 15 + shrine, 3 yr (Set) | Fnd, Set | Set's rule | Fnd §6.1 |
| 17 | Abandonment at households ≤ 2 (Set) vs < 2 (Fnd); Set's rule would kill 2-household fishing/ford hamlets at once | Set, Fnd | < 2 for every settled tier | Set §4.5; Fnd §6.4 |
| 18 | Founding kit: food 1 year (Fnd) vs 6 months + 6–9 from parent (Res); spring seed (Res) vs winter-grain parties leaving after harvest (Fnd §5.3) | Fnd, Res | Res owns kit contents, Fnd owns timing and logistics: 6 months carried + 6–9 months drawn from the mother only if within 2 days; seed for ~2 ha of the first crop actually sown (winter grain after a winter-grain harvest) | Res key table, §9 kit; Fnd §5.2 |
| 19 | Growth Fnd needs (1–2 %/yr open, 0.3–0.5 % full) vs Pop's (≈ 1.0 % open, ≈ 0 full) | Fnd, Pop | Pop (historically right: England stalled near 0 when full) | Fnd §11 |
| 20 | Fnd's test run used a 1.7 %/yr stand-in and claimed "~1 %/yr"; its own totals give 0.8 %/yr | Fnd | Note added: Pop's curve is canonical (~0.95 %/yr in a cradle with room), people totals ±30 % | Fnd §9.2 |
| 21 | Fnd timeline: 400–800 towns at Year 300 (avg ~1,500 people) = 20–40 % urban, vs Set's 5–8 % target | Fnd, Set | Town counts revised to Set's urban-share targets: Y50 10–20, Y100 30–60, Y200 60–120, Y300 150–300, Y600 700–1,000 | Fnd §9.2 |
| 22 | Surplus offered at market above harvest + **3 months** (Set) vs `SurplusAllowed` = harvest + **60 days** (Pop) | Set, Pop | Pop's `SurplusAllowed` | Set §5.3 |
| 23 | Clearing costs: sod 10, forest 60–120, scrub 25 wd/ha (Set) vs 3 ploughings + 5, 80, 30 (Res) | Set, Res, Fnd | Res `clear_land`; Fnd's per-household clearing rates stated as derived from it; wetland drainage (150+ wd/ha) stays Set's estimate | Set §4.4; Fnd §6.2 |
| 24 | Manpower: men 16–45 (Set), 17–44 (Pop), riders 15–50 (Fnd) | all | Pop `MenOfFightingAge` (17–44) for settled places; nomad riders = men 15–49 (cohort bands) | Set §7.1, §11.2; Fnd §8.2, §11 |
| 25 | Farmer ≥ 4 ha / Smallholder (cottar) < 2 ha (Set), gap 2–4 ha; Res calls 3–5 ha "smallholder" | Set, Res | Farmer ≥ 3 ha, Smallholder < 3 ha; Res says "small farmer" | Set §3.1; Res key table |
| 26 | Start day "~91" (Fnd) vs 90 (Set; `WeatherModel` day-of-year is 0-based) | Fnd | 90 | Fnd §3.3 |

### 1.2 Mechanics owned twice

| # | Mechanic | Docs | Owner now | Fixed in |
|---|---|---|---|---|
| 27 | Land pressure: Pop's `L` = households/capacity, Set's `P` = people/K (food), Fnd's `Pland` | Pop, Set, Fnd | **L** is the one land-pressure number (marriage, founding trigger, Set's land responses). Set's food ratio is kept as `FoodPressure` = Population/K, used only for abandonment and famine diagnostics (a collapsed village has low L but can have high FoodPressure) | Set §4.3–4.5, §9.2; Fnd §4; Pop §5 |
| 28 | "Who wants land": Set `EmigrantsReady` (households above 0.85 K), Pop `HouseholdsWantingLand`, Fnd "landless households" | all | Pop's `HouseholdsWantingLand`; `EmigrantsReady` is a cache of it | Set §4.4, §9.2, §9.4; Fnd §4; Pop §5 |
| 29 | Daily food ledger in Set (§4.2, `FoodKg`), Res (`PantryKcal`) and Pop ("the food system") | all | Res §8 (pantry, eaten = need × ration, `ReportEaten`); Set's fields are monthly mirrors | Set §4.2, §9.1, §9.2; Res §8 |
| 30 | Spoilage daily (Set) vs monthly (Res) | Set, Res | Monthly (Res) | Set §4.2 |
| 31 | Harvest computation in Set (no crop factors) and Res (no distance factor) | Set, Res | Res computes it, including Set's distance factor; Set books tithe and tribute on the result | Set §4.2; Res §4.2, §8 |
| 32 | Soil fertility rule (Set: 0.7–1.1, start 1.0; Res: 0.6–1.15, new land 1.15) and stored twice | Set, Res | Res's rule; stored once, in the settlement record's `Soil` byte | Set §4.4, §9.2; Res §4.2, §7 `FarmState` |
| 33 | Land ledger: Set's per-16 km-cell ledger vs Fnd's 2 km claim map | Set, Fnd | Fnd's claim map (`LandClaims`); a settlement claims whole 2 km cells within its radius; usable share from Fnd's site raster | Set §3.2; Fnd §10.2 |
| 34 | Settlement spatial index: 16 km (Set) vs 32 km buckets (Fnd) | Set, Fnd | Set's index on the 16 km weather grid | Set §9.3; Fnd §10.2 |
| 35 | Nomad mobile state: Set `MobileState` (≤ 4 grounds) vs Fnd `NomadClan` (4–30 range cells); movement rule in Fnd §8.3 and Res §4.4; herd in `NomadClan.Herd` and Res `Herds` | Set, Fnd, Res | Fnd owns movement and the `NomadClan` side table; Res owns herds (`Herds` slots); Set owns the record | Set §8, §9.2; Fnd §10.4; Res §4.4 |
| 36 | Mobile-kind enums: Fnd `Kind = Nomad`, flag `Mobile`; Set `CampKind` + `Mobility`; Pop `Lifestyle` | all | Set's record fields; Pop derives `Lifestyle` from them; Fnd's `SettlementKind` kept for fixed specialisations and history | Fnd §8.2, §10.4; Pop §10 |
| 37 | `LandUse` enum with 6 values (Set) and 13 values (Res), same name | Set, Res | Set's is the land ledger; Res's renamed `FieldUse` (recipe land type) with a mapping; `FarmState` keeps specialised hectares | Res §7; Set §9.2 |
| 38 | Building costs: Set's `millstone` (no such id), timber in t (Res: m³), mill 400 vs 500 wd, granary 300 vs 80 wd | Set, Res | Res `BuildingBill` where it has one (mill, granary); Set's estimates elsewhere, in Res ids and units | Set §3.3; Res §9 |
| 39 | Migration pull: Set's `Attractiveness` formula vs Pop's `Attract_j` from `Openings` | Set, Pop | Pop's formula; Set supplies `Openings` (0 during a food shortfall) | Set §5.3 |
| 40 | `Culture` record sketched in Fnd §10.4 and in README (owned by `culture.md`) | Fnd | `culture.md`; Fnd lists only what it sets at birth | Fnd §3.4, §10.4 |

### 1.3 Owned by no one (now assigned)

| # | Gap | Assigned to | Fixed in |
|---|---|---|---|
| 41 | `HouseholdCapacity` called by Pop and Fnd, never defined | Set §4.3: usable ha within the territory radius (own or free) ÷ middling ~12 ha + non-farm job slots; nomads `SheepUnits ÷ 150` | Set §4.3, §9.2, §11; Pop §5; Fnd §4, §11; Res §4.4 |
| 42 | `Openings`, `Sanitation`, neighbour list, nearest city read by Pop, not provided | Set | Set §4.3, §5.4, §9.2, §11; Pop §14 |
| 43 | Year-1 "established village kit" | Res `Founding.EstablishedKit` | Res §9; Fnd §3.3 |
| 44 | Frontier hardship ×1.3 for 3 years | Fnd calls Pop `AddMortality(s, 1.3, 36)` | Fnd §6.3, §11; Pop §14 |
| 45 | Houses for new households (timber, labour) | Set yearly review, Res peasant-house bill | Set §3.3 |
| 46 | Founding fields (`Kind`, `FoundingCause`, `KinLink`, `PastoralHeritage`, `Established`) not in the record | Set `FoundingInfo` side array | Set §9.2; Fnd §10.4 |
| 47 | README's per-settlement faith and minority culture/faith not in the record | Set `SettlementCore` (owned by culture/religion) | Set §9.2 |
| 48 | Daughters founded within 2.5 km are folded into the parent (Set) but Fnd did not know | Fnd §5.3 applies it | Fnd §5.3 |
| 49 | `reindeer` used by Fnd, not in the catalogue | **Open** (Res question 4); until then tundra clans are hunter bands | Fnd §8.1; Res §10 |
| 50 | Monthly mean temperature per cell (Pop) and snow-cover days (Set meadow factor): not in `WeatherModel` | **Open, code**: add two cheap per-cell accumulators to the weather daily step | — |
| 51 | Settlements use ship speed for water legs, but `TravelMode` has no `Ship` (only `ShipKmPerDay`) | **Open, code**: add `TravelMode.Ship` | — |
| 52 | Weather `Soil` (soil water, mm) and settlement `Soil` (fertility) share a name | **Open, code**: call the fertility field `SoilFertility` in code | — |
| 53 | Claim map uses `0 = free` but settlement ids start at 0 | Store id + 1 | Fnd §10.2 |

### 1.4 Cadence and ordering

| # | Issue | Decision | Fixed in |
|---|---|---|---|
| 54 | Set's yearly review staggered by id (1/12 a month) vs Fnd's check at harvest + 30 days | Both at harvest + 30 days in the settlement's cell; the founding check is step 3 of the review; places with no harvest use day `id mod 365`. Cost peaks after harvests (see §2), still well inside budget | Set §4.2, §9.1, §9.4; Fnd §4 |
| 55 | Res yearly step "at the winter-grain harvest" (spring/monsoon cells have none) | At the settlement's main harvest | Res §8 |
| 56 | No stated order at harvest or at month end | Fixed order below | Res §8; Set §4.2; this file |

**Order of work.** Daily, in one tick: (1) weather and crops (exists), (2) resources' daily ledger for every
settlement (pantry, fuel, herds, event checks), (3) harvest events for settlements whose cell harvested today:
Res harvest → seed reserve → Set tithe/tribute → stock, (4) on its staggered day (`id mod 28`), each settlement's
monthly step: Pop demography and ration plan → Res monthly (spoilage, pantry refill, herds, crafts) → Set
construction, (5) on harvest + 30, the yearly review including the founding check. **Month end** (single-threaded
merge, sorted by id): market exchange → crisis migration and disease spread → apply founding parties and
arrivals. **Month 10**: Pop life-cycle migration. **Day 0**: roll yearly statistics.

### 1.5 Contradictions with the owner's decisions, and degeneracy risks

| # | Issue | Decision | Fixed in |
|---|---|---|---|
| 57 | **Pace broken:** Year-1 cores (200 villages, σ 70 km, ≥ 6 km apart) give ~0.5 people/km²; the best spot's market centrality is ~265 against Set's threshold of 1,000. First towns would wait 150+ years, against "first towns after a generation or two" | Each core's first 20 % of villages (≈ 30–40, ≈ 2,500–3,000 people) go within 15 km of its best cell at ≥ 3 km spacing: centrality ~1,700–2,300 at once → market in the first decade, town in 25–60 years. Totals, 80/20 split and "scattered villages" frame unchanged. **Owner to confirm** (open question 1) | Fnd summary, §3.1, §3.2; Set §5.2, §7 |
| 58 | Towns as unlimited sinks would switch off the land brake (Pop warned) | `HouseholdCapacity` counts non-farm **job slots** only; `Openings` = 0 during a food shortfall | Set §4.3, §5.3 |
| 59 | Early villages may grow large before splitting: with capacity = land within ~2 km, a Year-1 village reaches L 0.7 at ~60 households (~70–120 years), whereas Fnd's test split villages early (mean ~80 people) | Accepted (realistic: villages of ~250–400 at maturity), flagged for calibration: expect fewer, bigger settlements in Years 50–100 than Fnd's table | Fnd §9.2 note |
| 60 | Pop's worked example starts daughters at L > 0.85; Fnd's rule starts at 0.7 | Fnd's rule; Pop's example is illustrative (not edited) | — |
| 61 | Owner decisions otherwise kept: humans only with `PeopleDef` hooks (Pop §12, `People` byte everywhere); grounded resources + 4 rare materials, no magic (Res §3); scattered villages + rare nomad clans at start (Fnd §3, §8); realistic pace (Pop §11, Set §7, Fnd §9) | — | — |

Realism checks that passed: life expectancy ~31 in a normal rural year (27–30 with crises), infant mortality
235–270 ‰, grain yields 0.6–1.0 t/ha at 4–5 : 1 on seed, 2,190 kcal/day, 7 %/yr granary loss, ~3.5 t of
firewood per household, harvest labour from a 13th-century source, towns as population sinks, ~0.5–1 %/yr growth
with stalls and crashes, nomad herds ~30 SU per person, zud losses on the Mongolian record. No runaway growth was
found: land (L), food (N) and town deaths each cap growth, and nomad herds are capped by winter forage.

---

## 2. Performance budget (200,000 settlements, ~30 game days per real second)

**Memory**

| Owner | Block | Bytes per settlement | At 200k |
|---|---|---|---|
| Pop | cohorts (3 × 18 floats), 12-month pregnancy pipe, ~25 scalars, disease | ~370 | 74 MB |
| Set | `SettlementCore` (incl. culture/faith, capacity) | ~205 | 41 MB |
| Set | `NeighbourList` (12 × id + travel-days) | 72 | 14 MB |
| Set | `FoundingInfo` (Fnd fields), sparse `TownState`/`Construction` | ~13 | 3 MB |
| Res | `Stockpiles` (16 inline slots, pantry, fuel; overflow for towns) | ~115 | 23 MB |
| Res | `Herds` (6 slots) | ~102 | 20 MB |
| Res | `FarmState` | ~30 | 6 MB |
| Pop | living notables (~1.5 per settlement × 40 B) | ~60 | 12 MB |
| **Per-settlement total** | | **~970** | **~195 MB** |
| Fnd | site raster (2 km, tile-sparse) | world | 60 MB |
| Fnd | claim map + cleared share + frontier table | world | ~20 MB |
| Weather (exists) | 16 km grid state and crops | world | ~30 MB |
| History | founding events, dead notables, event log (grows; can page to disk) | world | 40–100 MB over a long game |
| **Total** | | | **~350–400 MB**: fits easily in 8–16 GB |

**CPU** (core-seconds per real second; 8 cores = 8.0)

| Work | Cadence | Cost each | Core-s per real s |
|---|---|---|---|
| Weather + crops (exists; 42k land cells) | daily | ~0.3–0.5 µs per cell | 0.4–0.6 |
| Res daily ledger: pantry, fuel, herd forage/condition, event checks | daily | ~50 ops ≈ 30–60 ns | 0.2–0.4 |
| Harvest events (Res + Set tithe) | once a year each | ~0.2 µs | < 0.01 |
| Pop demography + ration plan | monthly, staggered | ~1 µs | ~0.2 |
| Res monthly (spoilage, pantry, herds, crafts, wear) | monthly | ~0.5–1 µs | 0.1–0.2 |
| Set monthly (construction, bookkeeping) | monthly | ~0.5–1 µs | 0.1–0.2 |
| Month-end merges: market exchange, crisis migration, disease spread | monthly | O(12) per settlement | 0.05–0.08 (mostly single-threaded) |
| Set yearly review incl. founding check | harvest + 30 | 5–20 µs | average 0.1–0.35; peaks 0.5–2 in the weeks after harvests |
| Pop life-cycle migration | Month 10 | ~1 µs | ~0.02 (one 0.2 s burst a year) |
| Fnd destination searches, nomad moves | yearly / monthly | small | < 0.01 |
| **Total** | | | **average ~1.2–2.0 (15–25 % of 8 cores); harvest-season peaks ~3 (~40 %)** |

Memory traffic: the daily sweep touches ~300 B × 200k ≈ 60 MB per game day ≈ 2 GB/s at top speed, well within a
desktop's bandwidth. The single-threaded share (month-end merges) is ~0.1 core. Rendering is extra and separate.
**Verdict: fits, with headroom.** The things to watch are the harvest-season peak of the yearly review (keep
neighbour queries on the grid index) and allocation-free month-end merges.

---

## 3. Owner's open questions (merged, with the designers' recommended defaults)

| # | Question | From | Recommended default |
|---|---|---|---|
| 1 | **Dense hearts in the Year-1 cores** (review addition, needed for "first towns after a generation or two"): keep them? | review | **Yes**, 20 % of each core's villages within 15 km. Without them the first towns come after ~150+ years |
| 2 | **Pace of filling the world**: ~0.8–1 %/yr where land is open; ~2.7 M people and ~29 % of good land reached by Year 300; full only after ~600–1,000 years. Is that the feel, or ~2× faster? | Pop Q2, Fnd Q2 | Keep the realistic pace (owner's decision). Faster: 500k start and Room⁴ roughly halve the time |
| 3 | About half of the Year-1 places start as **Hamlets** (< 15 households) by the tier rule. OK? | review | Yes (Domesday's average place was ~20 households) |
| 4 | **Plague-like pandemic** as a rare world event (~once per 400 years, 30–50 % deaths, then 150–300 years of waves)? | Pop Q1 | No default given; reviewer suggests **on**, only once long-distance trade exists, with a world option to turn it off |
| 5 | Nomads breed a little more slowly (×0.85): keep? | Pop Q3 | Keep |
| 6 | Town at 500 people and City at 10,000: right thresholds? Let cities grow past 60–100k? | Set Q1, Pop Q4 | Yes to 500 / 10,000; let transport cost and job slots limit big cities (the death penalty caps at ×1.75) |
| 7 | Lord's **charter** required for a Town? | Set Q2 | No: it only protects and boosts a market |
| 8 | Keep **ruins** on the map for 150 years (visible below 60 km)? | Set Q3 | Yes |
| 9 | Show village **field territories** at close zoom? | Set Q4 | Later, as a faint ring or field decal |
| 10 | **Nomad hordes** visible at continental zoom from 2,000 people? | Set Q5 | Yes |
| 11 | Fold daughters within 2.5 km into "outlying hamlets" (record budget)? | Set Q6 | Yes |
| 12 | Start one continent **empty** as a frontier? | Fnd Q1 | No: every large landmass has villages |
| 13 | **Sea colonisation** from Year 1, or only after boats/ports? | Fnd Q3 | Hook now; enable once a coastal settlement has boats or a harbour |
| 14 | Nomad share and **raiding** aggressiveness | Fnd Q4 | 2–5 % of people; trade first, raids driven by herd hunger |
| 15 | **Hunter bands** as simulated clans or background? | Fnd Q5 | No default given; reviewer suggests simulated (a few dozen, cheap) |
| 16 | Bake a few dozen **desert oases**? | Fnd Q6 | Yes |
| 17 | A second, spring-sown crop field per weather cell? | Res Q1 | Not now (spring field shares the winter field's season); cheap later |
| 18 | How many **mithril / adamantine** deposits; only some peoples can work them? | Res Q2 | 3–8 and 5–10; anyone with deep mines and master smiths, dwarves later get a skill bonus |
| 19 | **Horse meat** taboo per culture? | Res Q3 | A per-culture flag (`culture.md`); nomads eat horse |
| 20 | Add **reindeer**, donkeys/mules, hopped beer? | Res Q4 | Add `reindeer` now (founding places tundra herders); the others later |
| 21 | Silver **coin** as a resource from the start? | Res Q5 | Bullion only until the economy milestone |

---

## 4. Canonical key numbers (one place to look)

| Quantity | Value | Owner |
|---|---|---|
| Household size | rural mean ≈ 4.7 (computed from cohorts; never hard-code 5); founding-party household ≈ 3.9 | Pop §5 |
| Food need | 2,190 kcal/day = 0.66 kg GE/day = 242 kg GE/yr per person; ≈ 1.15 t GE per household | Pop §6 |
| Diet | temperate: grain 65 %, ale 10 %, pulses 5 %, dairy 8 %, meat/fish 6 %, veg 4 %, fats 2 %; steppe nomads 25 % grain | Res §5.1 |
| Seed (kg/ha sown) | wheat 160, rye 150, barley 200, oats 200, pulses 180, millet 15, rice 80 | Res §4.2 |
| Gross yield | crop model: 0.6–1.0 t/ha normal (base 0.95 / 0.75 / 0.9 × biome fertility) | `CropModel` |
| Net per arable ha | ≈ 0.35 t (three-field, temperate forest soil, after seed and fallow) | Res §4.2 |
| Land per household | middling 6 ha arable (fallow incl.) + 1 meadow + 3 pasture + 2 woodland + 0.2 garden ≈ 12 ha (temperate); squeezed 4–5 ha arable (~8 total), comfortable 8–10 (~15–18 total) | Res, Set §3.2 |
| Household capacity | usable ha within the territory radius (own or free) ÷ 12 ha + non-farm job slots; nomads SU ÷ 150 | Set §4.3 |
| Land ratio L | daughters possible from 0.7 (chance up to 0.35/yr at 1.0, 0.5 above); marriage normal at ~0.92; full villages settle at ~1.05–1.1; crowded 1.2+ | Pop §4–5, Fnd §4 |
| Labour | 0.47 worker-equivalents/person (0.55 at peaks); harvest 8 wd/ha winter grain, 6 spring; reaping window 20 days, then 1 %/day loss; household reaps ~5.6 ha winter / ~7.5 ha spring grain per window; one plough team per ~72 ha, ≥ 1 ox per 9 ha | Pop §7, Res §4.2 |
| Clearing | forest 80 wd/ha, scrub 30, sod 3 ploughings + 5 wd; ≈ 0.6–1 ha forest per household-year | Res §4.5, Fnd §6.2 |
| Tiers | Hamlet 1–14 households; Village ≥ 15 + shrine/temple (3 yr; down < 10 for 5 yr); Town ≥ 500 people, market ≥ 10 yr, hinterland ≥ 1,500, non-farm ≥ 25 %, food imports ≥ 10 % (5 yr; down < 350 for 10 yr, at once < 200); City ≥ 10,000 + 3 of 6 functions (5 yr; down < 7,000 or < 2 functions for 10 yr, at once < 4,000) | Set §7 |
| Market | centrality ≥ 1,000 people within ⅓ day's walk (falling to 0 at ½ day); no rival within 10 km unless ≥ 1.5× bigger; closes if < 500 attend for 10 yr | Set §5.1 |
| Spacing | villages 3–3.5 km mature (Year-1 ≥ 6 km; hearts ≥ 3 km); markets 8–11 km; towns 15–25 km; cities 130–250 km; territory radius ≤ 3 km (start 2 km); fold daughters within 2.5 km | Set §2.2, §3.2; Fnd §3.2 |
| Founding party | 3–15 households (12–30 % of the mother's), fission 25–50 %; moves: local 70 % (median 6 km, cap 15), next valley 25 % (15–60 km), leap 5 % (60–300 km); failure ~5 / 10–15 / 20–40 % | Fnd §5 |
| Abandonment | households < 2, or people < 30 % of the 20-yr peak and FoodPressure > 1.2 | Set §4.5, Fnd §6.4 |
| Mortality multipliers | towns by size ×1.00 (2,000) / 1.15 (4,000) / 1.30 (8,000) / 1.45 (16,000) / 1.60 (32,000) / 1.75 (64,000+), × (1 − 0.3·Sanitation); hunger ×1.1 (N 0.9), 1.9 (0.8), 3.5 (0.7), 9 (0.5); pioneers ×1.3 for 3 yr; nomads cold ×1.3 | Pop §3, Fnd §6.3 |
| Growth | open land ≈ +1.0 %/yr with crises (+1.15 % without); L ≈ 0.92 +0.65 %; full ≈ 0; crowded −0.5 %; towns −0.1 % (4,000) to −1.4 % (64,000+); multi-century 0.2–0.5 % | Pop §4, §11 |
| Start (Year 1, Month 4 day 1 = day 90) | ~3,000 places, ~250k people (median 15 households, 6–40; ~half Hamlets); 12–16 cores with 80 % of villages, each with a dense heart of ~2,500–3,000 people; 20 % in 80–120 pockets; ~12 nomad clans (~8k, ~3 %); 0 towns | Fnd §3 |
| Nomads | clans 100–2,000 (median ~500), hunter bands 30–150; ≈ 30 SU per person (viable ≥ 10); 6–12 new clans per century; 2–5 % of people | Fnd §8, Res §4.4 |
| Storage and fuel | grain 0.6 %/month in a granary at 10 °C (×2 without); firewood 1.1 t + 0.8 kg/heating degree-day per household ≈ 3.5 t/yr temperate | Res §6, §5.2 |
| Pace targets | first towns Year 25–60; towns in every core by 100–150; first city 150–400; kingdoms after 1–3 centuries; urban share < 3 % at Year 50, 5–8 % at 300, 12–18 % at maturity | Set §2.1, §7 |

---

## 5. Proposed build order (smallest playable slice first)

1. **Settlement store and clock hooks**: `SettlementStore` (SoA core: id, position, cell, tier, households,
   `Soil`), grid index on the 16 km weather grid, counter-based RNG streams, the daily/monthly/yearly scheduler
   with the order in §1.4. Add the two weather accumulators (monthly mean temperature, snow-cover days).
2. **Population core** (`Demography`): cohorts, monthly step, Poisson below 3,000, human `PeopleDef`, households,
   `LandRatio`. Headless test against Pop §4.3 and §11 (e0 ≈ 31, +1.0 %/yr on open land, ≈ 0 when full).
3. **Resources minimum**: catalogue subset (wheat, rye, barley, oats, pulses, hay, straw, oxen, cattle, sheep,
   pigs, firewood), three-field/two-field farming from `CropModel.LastYield`, seed reserve, `Stockpiles`, the
   daily ledger with Pop's ration plan, monthly spoilage, `FoodStockKgGE`, `SeedReserveKg`.
4. **Settlements minimum**: territory and claims on the 2 km grid (a simple usable-share map is enough before the
   full site bake), `HouseholdCapacity`, K, Hamlet/Village tiers, abandonment, the yearly review skeleton.
5. **Year-1 placement and daughter villages** (`founding.md` §3–§6, local and next-valley moves; site score S
   computed at load from biome, slope and rivers until the raster is baked).
   **→ Smallest playable slice:** the whole world at ~3,000 villages, headless and on the map with Hamlet and
   Village icons: villages grow, starve in bad years, split, spread over the empty land. Calibrate against
   Fnd §9.2 and Pop §11.
6. **Markets and towns**: centrality, market links, occupations and job slots, monthly market exchange,
   Village → Town, `Openings`, life-cycle and crisis migration, the urban penalty and `Sanitation`.
7. **Herds and nomads**: `Herds` with `Pasture`/snow, nomad clans with seasonal moves, trade/raid contact,
   settling (add `reindeer` if approved).
8. **Epidemics** and later the pestilence event; notables and the history log.
9. **Cities**: transport cost, hubs, institutions and building bills, crafts and recipes, fairs.
10. **Specialised foundings** (fishing, salt, mining camps), rare materials and starmetal events; lord-planned
    and religious foundings when politics and religion arrive.
