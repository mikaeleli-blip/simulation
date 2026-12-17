# Review: population, resources, settlements, founding (Dec 2026)

Independent review of the four design documents against `README.md` (the authority) and the code that exists
(`CropModel.cs`, `WeatherModel.cs`, `Travel.cs`). The fixes listed below have been applied in the four documents.
`culture.md`, `language.md` and `religion.md` were reviewed afterwards in **Part 2** (end of this file), which
also added small entries to the four core documents; §3 below is now the one merged list of the owner's open
questions from all seven documents.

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
neighbour queries on the grid index) and allocation-free month-end merges. With culture, language and religion
added the total is ~380–440 MB and ~1.3–2.1 cores on average (Part 2, §P2.3).

---

## 3. Owner's questions (all seven documents, merged) — all answered, Dec 2026

The owner answered every question on the build board (Dec 17, 2026): 33 as recommended, 3 with his own
answers (4, 10, 12), 3 earlier (3, 9, 15). Decisions are applied in the documents.

One deduplicated list from `population.md`, `resources.md`, `settlements.md`, `founding.md`, `culture.md`,
`language.md`, `religion.md` and the two reviews. Grouped by topic; groups and questions run from most to least
important. "From" names the source questions (Pop, Res, Set, Fnd, Cul, Lang, Rel; "review" = added by a review).
Answered and removed: horse meat (Res Q3) is now a per-culture food taboo (`culture.md` `FoodTaboos`).

**A. The start and the pace of the world**

| # | Question | From | Recommended default |
|---|---|---|---|
| 1 | **Dense hearts in the Year-1 cores** (needed for "first towns after a generation or two"): keep them? | review | ✅ **Decided (owner): as recommended** — **Yes**, 20 % of each core's villages within 15 km. Without them the first towns come after ~150+ years |
| 2 | **Pace of filling the world**: ~0.8–1 %/yr where land is open; ~2.7 M people and ~29 % of good land by Year 300; full only after ~600–1,000 years. That feel, or ~2× faster? | Pop Q2, Fnd Q2 | ✅ **Decided (owner): as recommended** — Keep the realistic pace (owner's decision). Faster: 500k start and Room⁴ roughly halve the time |
| 3 | **Day-one diversity**: ~100–150 small peoples in ~40–60 families, or ~30–50 bigger ones (one per core and large pocket group)? | Cul Q1 | ✅ **Decided (owner): ~100–150** |
| 4 | **Pace of cultural change**: a group cut off more than ~7 days' walk becomes its own people after ~150–400 years (typically 200–300), its speech its own language ~150–300 years later, and family likeness in names fades after ~1,000–1,500 years. Right feel? | Cul Q4, Lang Q4 | ✅ **Decided (owner): keep the pace, but split two ways — neighbouring regions still in contact become branches of one people (close, like regional duchy-peoples of one stock); only groups that move far away and lose touch become strongly different daughter peoples. Applied in culture.md §2.5, §2.7, §3.3–3.4a and language.md §5.3** |
| 5 | About half of the Year-1 places start as **Hamlets** (< 15 households). OK? | review | ✅ **Decided (owner): as recommended** — Yes (Domesday's average place was ~20 households) |
| 6 | Start one continent **empty** as a frontier? | Fnd Q1 | ✅ **Decided (owner): as recommended** — No: every large landmass has villages |
| 7 | **Sea colonisation** from Year 1, or only after boats/ports? | Fnd Q3 | ✅ **Decided (owner): as recommended** — Hook now; enable once a coastal settlement has boats or a harbour |
| 8 | Bake a few dozen **desert oases**? | Fnd Q6 | ✅ **Decided (owner): as recommended** — Yes (anchors for camel clans, caravan stops and the oasis peoples of `culture.md` §2.8) |

**B. What cultures and faiths may contain**

| # | Question | From | Recommended default |
|---|---|---|---|
| 9 | **Dark customs and sacrifice** | Cul Q2, Rel Q1 | ✅ **Decided (owner): everything allowed**, incl. human sacrifice, head-taking, retainer burial, infant exposure (rare, tied to causes; world setting to switch the darkest off). Applied in `culture.md` pool U and `religion.md` rites |
| 10 | **Gender roles**: weighted by the land (men-led more common under plough and herding; women-led and mother's-line peoples in ~15–25 % of cultures), or an even split for fantasy? | Cul Q3 | ✅ **Decided (owner): per culture — the land tilts the odds, founders, history and chance decide. Applied in culture.md §9** |
| 11 | **Religious violence**: persecution and refugees on; holy wars only once politics exists? | Rel Q4 | ✅ **Decided (owner): as recommended** — Yes |
| 12 | **Monotheism** rare by design (needs a large, moralising faith and a reform)? | Rel Q3 | ✅ **Decided (owner): all kinds of faith from Year 1 (monotheist, pantheist, dualist, non-theist too), pantheons the most common. Applied in religion.md §2.7 and §3.5** |
| 13 | **Miracles**: nothing supernatural happens; "the rain came after the rites" is chronicle colour only? | Rel Q2 | ✅ **Decided (owner): as recommended** — Agreed: no miracles (owner's "no magic") |
| 14 | **Prophets as characters**: a short life story in the chronicle for prophets and reformers? | Rel Q5 | ✅ **Decided (owner): as recommended** — Yes (cheap: they are notables already) |

**C. Population and health**

| # | Question | From | Recommended default |
|---|---|---|---|
| 15 | **Plague-like pandemic** as a rare world event (~once per 400 years, 30–50 % deaths, then 150–300 years of waves)? | Pop Q1 | ✅ **Decided (owner): on** once long-distance trade exists; world option to turn it off |
| 16 | Town at 500 people and City at 10,000: right thresholds? Let cities grow past 60–100k? | Set Q1, Pop Q4 | ✅ **Decided (owner): as recommended** — Yes to 500 / 10,000; let transport cost and job slots limit big cities (the death penalty caps at ×1.75) |
| 17 | Nomads breed a little more slowly (×0.85): keep? | Pop Q3 | ✅ **Decided (owner): as recommended** — Keep |

**D. Nomads**

| # | Question | From | Recommended default |
|---|---|---|---|
| 18 | **Nomad share and raiding** aggressiveness | Fnd Q4 | ✅ **Decided (owner): as recommended** — 2–5 % of people; trade first, raids driven by herd hunger × the clan culture's `RaidPropensity` |
| 19 | **Hunter bands** as simulated clans or background? | Fnd Q5 | ✅ **Decided (owner): as recommended** — Simulated (a few dozen, cheap; they already get their own cultures) |
| 20 | **Nomad hordes** visible at continental zoom from 2,000 people? | Set Q5 | ✅ **Decided (owner): as recommended** — Yes |

**E. Settlements and the map**

| # | Question | From | Recommended default |
|---|---|---|---|
| 21 | Lord's **charter** required for a Town? | Set Q2 | ✅ **Decided (owner): as recommended** — No: it only protects and boosts a market |
| 22 | Fold daughters within 2.5 km into "outlying hamlets" (record budget)? | Set Q6 | ✅ **Decided (owner): as recommended** — Yes |
| 23 | Keep **ruins** on the map for 150 years (visible below 60 km)? | Set Q3 | ✅ **Decided (owner): as recommended** — Yes |
| 24 | **Culture names on the map** in spaced capitals at continental zoom; default map colour by culture or by family? | Cul Q5 | ✅ **Decided (owner): as recommended** — Names yes; colour by culture, with *family* as a map mode |
| 25 | **Place names** in each place's own people's language, or optionally as one chosen culture calls them? | Lang Q2 | ✅ **Decided (owner): as recommended** — Own language (exonyms on the card) |
| 26 | Names with **meanings in tooltips**, or a mode showing English meanings ("Old Spring")? | Lang Q3 | ✅ **Decided (owner): as recommended** — Tooltips; an English-meaning mode later |
| 27 | **Month names** per culture, from its own farming and festival year ("sowing-month")? | Lang Q5 | ✅ **Decided (owner): as recommended** — Yes (cheap: 12 compounds per language, ties into the merged calendar) |
| 28 | Culture card: **values** as plain words only, or also the slider numbers? | Cul Q6 | ✅ **Decided (owner): as recommended** — Words, numbers on hover |
| 29 | Show village **field territories** at close zoom? | Set Q4 | ✅ **Decided (owner): as recommended** — Later, as a faint ring or field decal |
| 30 | Plain a–z names, or a few **accented letters** (ä ö ë á)? | Lang Q1 | ✅ **Decided (owner): as recommended** — Plain a–z; accents as a world setting |

**F. Resources**

| # | Question | From | Recommended default |
|---|---|---|---|
| 31 | How many **mithril / adamantine** deposits; only some peoples can work them? | Res Q2 | ✅ **Decided (owner): as recommended** — 3–8 and 5–10; anyone with deep mines and master smiths, dwarves later get a skill bonus |
| 32 | Add **reindeer**, donkeys/mules, hopped beer? | Res Q4 | ✅ **Decided (owner): as recommended** — Add `reindeer` now (founding places tundra herders); the others later |
| 33 | A second, spring-sown crop field per weather cell? | Res Q1 | ✅ **Decided (owner): as recommended** — Not now (spring field shares the winter field's season); cheap later |
| 34 | Silver **coin** as a resource from the start? | Res Q5 | Superseded by `currency.md`: coin is tracked as money stock, not a resource; money climbs from standard goods to weighed metal to coins over the centuries (its own open questions are in `currency.md` §14) |

**G. Other peoples later (elves, dwarves…)**

| # | Question | From | Recommended default |
|---|---|---|---|
| 35 | Give other peoples a **sound bias** in their languages, or keep them as random as humans? | Lang Q6 | ✅ **Decided (owner): as recommended** — As random as humans, with at most a mild weight on 1–2 sound flavours, so they never become one stereotype |
| 36 | May other peoples **share faiths** with humans? | Rel Q6 | ✅ **Decided (owner): as recommended** — Universal faiths may cross peoples; folk faiths stay with their people |

---

## 4. Canonical key numbers (one place to look)

Culture, language and religion numbers (Year-1 counts, split and spread rates, bytes per settlement) are in
Part 2, §P2.4.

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

---
---

# Part 2: culture, language and religion (Dec 2026)

Independent review of `culture.md`, `language.md` and `religion.md` against `README.md` (section "Culture,
language and religion") and the four reconciled core documents. All fixes below are applied; where the
culture/language/religion documents needed something the core documents lacked, a small entry marked
"review" was added to the core document's data layout or Interfaces.

## P2.1 Verdict (plain language)

**Yes: the three documents are strong and now fit each other and the core design.** They follow the owner's
decisions well: cultures exist from Year 1 in villages and clans, long before states; each new culture is
cooked from land, founders, history and chance, with coherence rules and an explicit anti-repetition test, so
two desert villages grow into different peoples; sounds never follow climate, so two desert languages never
sound alike by rule; faiths are their own system with folk faiths, prophets, spread, sects and theocracy hooks.

The problems were the ones parallel writing leaves behind: the same data stored twice (minority culture and
faith ids in two places), interface fields that one side read and the other never sent (the parent faith at a
split, `Contact`, `YearsApart`), multipliers no core document applied (marriage and household customs, refugee
welcome, building bias, tithes), one real double-ownership (festivals and holy days both changing work days and
food), one rate that was ~5× off its own target (prophets), and a handful of details that echoed real cultures
or religions (a seven-year debt release, three days of guest right, horse-tail standards, two sample names that
are real places). None needed redesign. The owner's choices that remain are in the merged list in §3.

## P2.2 Issues found and decisions

"Cul" = `culture.md`, "Lang" = `language.md`, "Rel" = `religion.md`; Pop, Res, Set, Fnd as in Part 1.

**Interfaces between culture, language and religion**

| # | Issue | Docs | Decision | Fixed in |
|---|---|---|---|---|
| C1 | Minority culture id and share stored in `SettlementCore` **and** `CultureStore`; main/minor faith and share in `SettlementCore` **and** `ReligionState` | Cul, Rel, Set | `SettlementCore` holds them (the only copy); `CultureStore` 39 → 36 B; `ReligionState` ~15 B | Cul §0, §6; Rel key numbers, §3.6, §5; Set §9.2 |
| C2 | `FaithInputs` had no origin or parent faith, yet religion makes local variants at splits and syncretic faiths at hybrids; its axes comment listed 10 axes, religion reads 13 | Cul, Rel | Added `Origin`, `ParentFaith`, `SecondFaith`, `SecondShare`; all 16 axes | Cul §8.1; Rel §1 |
| C3 | `Culture.FaithId` meant both "its own folk faith" (religion's +0.2 hold, −0.4 for another's folk faith) and "what its people hold now" | Cul, Rel | `FolkFaithId` (from birth) added; `FaithId` = the majority faith, decadal. A split's new folk variant relabels the daughter's settlements | Cul §6; Rel §1, §3.2, §3.6 |
| C4 | `FaithPull` added as one vector; religion says by faith share | Cul, Rel | `Σ share_f · FaithPull_f` over main and minority faith | Cul §3.2 |
| C5 | Faith `CustomRules` were never applied by culture's custom-change step, which religion relies on | Cul, Rel | New §3.7 step 9 (favour ×2, ban, require at 0.15/decade, inside the 1 core / 2 flavour cap) and a `faithRule` weight at birth | Cul §2.3, §3.7 |
| C6 | Theocracy leaning: "+ clergy-power tenets", no weight | Cul, Rel | + 0.5 · `ClergyPower` of the main faith | Cul §4.2 |
| C7 | Assimilation used faith same/different (1 / 0.5); religion provides a graded `FaithSimilarity` | Cul, Rel | `Faith` = 0.5 + 0.5 · `FaithSimilarity` | Cul §3.5 |
| C8 | `Contact(c, d)`, `CultureFlip`, festival calendar and arrivals read by Lang/Rel/Pop but not offered; `Similarity` = 1 − D/2 could go negative (D reaches ~3.4) | Cul, Lang, Rel | Listed in Cul §8.1; similarity clamped to 0..1 | Cul §8.1 |
| C9 | `EnvClass` (8 classes) sent to Lang and Rel with no rule to derive it | Cul | Strongest component of the hearth `EnvProfile` | Cul §8.1 |
| C10 | A split's dialect started with 1–2 sound changes even after 150–400 years apart | Cul, Lang | `YearsApart` added to `LanguageRequest`; the dialect starts with `YearsApart` × the normal rate (typically 2–3) | Cul §8.1; Lang §1, §5.3 |
| C11 | Language fixes a notable's name by `NameStockId`/`NameIndex`/`BynameId`; `population.md`'s `Notable` had only `NameSeed` | Lang, Pop | Fields added (+10 B per notable) | Pop §13; Lang §9.2 |
| C12 | No `NameId` in the settlement record | Lang, Set | `int NameId` in `SettlementCore` (≈ 209 B) | Set §9.2, §11 |

**Things the three documents needed from the core documents**

| # | Issue | Docs | Decision | Fixed in |
|---|---|---|---|---|
| C13 | **Calendar owned twice**: culture festivals (work days, feast food, wedding month, lean-month fast) and faith holy days, fasts, feasts and rest cycle all changed work, food and seasonality, and `population.md` read neither | Cul, Rel, Pop | Culture owns festival customs and their sizes (`FestivalCalendar`); religion owns faith holy days and **builds one merged monthly calendar** per settlement (5 bytes); population applies it: wedding/conception multipliers, a food factor that scales need too (a fast is not hunger), and `CalendarWork` measured against the ~50 rest days already in `DayFactor`. Harvest dispensation uses the canonical 20-day reaping window (Rel said 28) | Cul §1.4, §4.1; Rel §4.2, §5; Pop §4.1, §6.2, §7.1, §16 |
| C14 | Charity "+0.03–0.08 ration floor" had no food behind it (no social strata) | Rel, Pop, Res | Tithe grain forms a **temple reserve**, kept out of `FoodStockKgGE` like the seed reserve (cap: charity share × a year's need) and released when the ration falls below 0.85 (`CharityReleaseKg`) | Rel §4.2–4.3; Pop §6.2; Res §9; Set §4.2 |
| C15 | Tithe fixed at ~10 % (Set) vs 0–10 % by faith (Rel) | Set, Rel | `TitheShare(s)`: folk 0–3 %, temple cults 3–6 %, organised 5–10 %; Set books it at harvest; hamlets pay through the month-end merge | Set §3.2, §4.2; Rel §4.3 |
| C16 | Clergy: Set 2–3 % (market towns) to 4–6 % (cities) vs Rel 1–3 % in towns | Set, Rel | Rel's `ClergyWanted` reproduces Set's mix; Set turns it into job slots × `ClergyShareMult` | Rel §3.3; Set §3.1 |
| C17 | Care for the sick, pilgrim travellers, celibate clergy not in population | Rel, Pop | `EpidemicCareMult` on outbreak deaths; pilgrim flows count as travellers; `CelibateShare` in `MenAvailable` | Pop §4.1, §8, §14 |
| C18 | Culture's marriage, household, fertility and migration multipliers applied nowhere | Cul, Pop | Applied: marriage-age shift, never-married shift, elasticity scale, `HouseholdsPerCouple` in the household formula, `MigrationPropensity` × push, `ReserveMonths` in `SurplusAllowed`. The undefined "long nursing" custom removed from `FertilityMult` (it would double nomads' `LifestyleFert`) | Pop §4.1, §5, §6.2, §9, §14; Cul §4.1 |
| C19 | Migrants and refugees carried no culture or faith, so minorities could not form | Cul, Rel, Pop | Every `CohortSet` carries its origin's culture and faith tags; `AddGroup` calls `OnArrival`; crisis and persecution refugees × `RefugeeWelcome` | Pop §9, §14 |
| C20 | Settlements: `BuildBias`, clergy/warrior multipliers, fair month, town culture shares, yearly-review steps and events missing; the water-purity taboo had the wrong sign ("urban health −0.03" in a scale where + is healthier) | Cul, Set | Wired in; `SanitationMod` +0.1; `FairMonth` from Rel; town culture shares are `CultureStore.TownMix` (not `TownState`); yearly review steps 9 (culture) and 10 (religion); silhouette class on icons | Set §3.1, §3.3, §5.4, §9.2, §9.4, §10, §11; Cul §1.4, §4.1, §8.2 |
| C21 | Founding: §3.4's placeholder seeding (one culture per core, 250 km rule) contradicted `culture.md` §2.7; its `Culture` sketch duplicated the record; culture multipliers unused; events not reported | Fnd, Cul | `SeedYear1` replaces §3.4; sketch superseded; `FoundingEagerness`, `PressureTolerance`, `FissionMult`, `LeapShareMult`, `KinBias`, `KinAidShare`, `RaidPropensity`, `Vengeance`, `TributeAcceptance`, `SettleMult` wired in; raids (both sides), leaps, settling, pastoralisation reported; religious houses from Rel §4.3; settlements named in the founding merge | Fnd §2.3, §3.4, §4, §5.3, §6.5, §7.8, §8.2, §8.4, §8.5, §10.4, §11 |
| C22 | Resources: no food taboos, diet shift or drink choice, no "which animals live where", no craft families, timber-frame houses only | Res, Cul | `FoodTaboos` in diet and cull plan; `DietShift`/`DrinkChoice`; `Species.KeepIn`; `Recipe.CraftFamily`; house bills by material (mud brick, stone, turf, reed, tent); harvest, herd-loss and plenty events; Res Q3 (horse meat) answered. Also repaired a merged table row in Res §9 | Res §4.3, §5.1, §5.3, §7, §9, §10 |
| C23 | `ReserveMonths` sent to "settlements food plan", but the carry-over is population's `SurplusAllowed`; `FeastShare` had no reader; `HerdBias` used a per-settlement flag inside a per-culture cache | Cul | Readers corrected (Pop `SurplusAllowed`; Res monthly step; the reader adds `PastoralHeritage`) | Cul §4.1 |

**Owner-decision violations (real-world echoes) and coherence**

| # | Issue | Docs | Decision | Fixed in |
|---|---|---|---|---|
| C24 | "Year of renewal: debts forgiven every **7th** year" (custom) and Jetiti's "debt release every 7th year" echo a real religious law | Cul, Rel | Parameter 5–12 per culture; Jetiti every 9th year | Cul §1.4; Rel §7 |
| C25 | "Sacred guest right … for **three days**" (and the Doskel "feed any stranger for three days") echo a famous real desert custom | Cul | Parameter 1–9 days | Cul §1.4, §2.8 |
| C26 | Horse-tail standards (banner shape, the Hrunna banner, the nomad map icon), "ger" and "khan" are real steppe markers (language even filters *khan*) | Cul, Set, Res, Fnd | Streamer pole / pole standard / tent / war-leader | Cul §2.8, §5.3; Set §10; Res §5.3, §9; Fnd §8.2 |
| C27 | Sample names that fail language's own filters: *Dubino* (a real town), *Tugun* (a real place, produced by a sound change) | Lang | *Dubinri*; new rule: a name a sound change would turn into a filtered word keeps its old form (Tokun stays Tokun) | Lang §3.3, §8 |
| C28 | Real feast names used as labels ("Martinmas slaughter", "stands in for Lent", "Cistercian-like") | Res, Pop, Fnd | Neutral wording; the research basis is kept as research | Res §4.3; Pop §16; Fnd §7.8 |
| C29 | The Doskel (a Year-1 clan) were said to avoid `Wells` because two oasis peoples held it "by then", but the desert is empty at Year 1 and the oasis peoples arise centuries later | Cul | Reason rewritten (land and founders weight `Salt` and `Oath`) | Cul §2.8 |
| — | Anti-repetition checked and kept as designed: culture distance test + rarity factor, languages distinct from unrelated neighbours with sounds independent of land, faith uniqueness + echo guard. Remaining real-world references are research citations for mechanisms, which the README allows | all | — | — |

**Overlaps: one owner each**

| # | Mechanic | Owner now |
|---|---|---|
| C30 | Festivals, calendar, holy days, fasts, feasts | culture owns festival customs; religion owns faith holy days and computes the merged calendar; population applies it (C13) |
| C31 | Taboos (incl. food) | culture owns the customs; religion acts only through `CustomRules` and by giving them meaning; resources applies `FoodTaboos` |
| C32 | Burial | culture (custom); religion's afterlife must fit it (already consistent) |
| C33 | Aid in bad years | kin aid = culture `KinAidShare` (Fnd §6.5's fixed 20 % is now its average); same-faith charity from religion on top |
| C34 | Clergy numbers and tithe | religion sets `ClergyWanted` and `TitheShare`; settlements assigns slots and books the tithe |

**Pace and cost**

| # | Issue | Docs | Decision | Fixed in |
|---|---|---|---|---|
| C35 | Prophet rates (0.0004 per Town, 0.000002 per village per year) gave ~20–35 movements a century at Year 300 and ~90–110 at Year 600, against the stated 3–6 and 15–25 | Rel | 0.0001 and 0.0000002: ~4–5 per century at Year 300, ~20 at Year 600, ~0.1 before towns | Rel §3.5, key numbers |
| C36 | Long-game counts: 2,000–5,000 languages and 1,000–4,000 faiths, but culture births give ~1,000–2,000 cultures ever | Lang, Rel | ~1,000–2,500 languages incl. dialects; ~800–2,000 faiths; memory recomputed | Lang key numbers, §6; Rel key numbers, §5 |
| C37 | Year-1 counts: `k = round(villages/60)` gives ~3 sisters per core, not the stated ~3.5; the summary counted clans on top of the 100–150; hidden family roots unclear | Cul, Lang, Rel, Fnd | `k = round(villages/50)` (3–4); clans inside the 100–150; hidden roots only for families of ≥ 2 cultures (≤ 40–60 proto records) | Cul §0, §2.7; Lang, Rel key numbers; Fnd §3.4 |
| C38 | Split, language and founding pace checked together: early frontier leaps (Years ~50–150) reach > 7 days from their heartland → first daughter peoples ~Year 200–450, their own languages ~Year 400–750; organised faiths need towns with temples (~Year 150–300); conversions take ~2 centuries. This fits first towns at 25–60, kingdoms at 100–300 and good land filling over 600–1,000 years | all | Consistent; only C10 changed | — |
| C39 | Culture and religion said their yearly work was "spread over 12 months", but yearly reviews bunch after harvests; settlement naming ran entirely in the single-threaded founding merge (up to ~0.2 s in a busy month) | Cul, Rel, Lang | Texts corrected (peaks stay small); name candidates are built in parallel during the review and the merge only checks uniqueness (~2–5 µs each) | Cul §6; Rel §5; Lang §6 |

**Still open (not decisions for the owner, work for later):** the culture split calibration came from a
throwaway Monte Carlo of one separated group; internal splits, hybrids and conversion rates need a test run with
the real founding model. Language's echo test needs its offline data (trigram models, GeoNames and name lists,
licences checked). Politics (M4) and economy (M3) hooks — polity reach, conquest, state faith, trade contact,
jargons — stay hooks. A long-nursing custom is a later hook.

## P2.3 Combined performance budget (200,000 settlements, ~30 game days per real second)

**Memory**

| Owner | Block | Bytes per settlement | At 200k |
|---|---|---|---|
| Part 1 blocks | cohorts, `SettlementCore`, neighbours, founding info, stocks, herds, farm state, notables | ~970 | ~195 MB |
| Set | `NameId` added to `SettlementCore` (≈ 209 B) | +4 | +0.8 MB |
| Cul | `CultureStore`: `Dev` 16 × 2 B, `SepYears`, `MixDecades`, `Reach` (minority id and share are in the core) | 36 | 7.2 MB |
| Rel | `ReligionState`: temple faith, temple land, tension, last conversion, temple reserve, 5 calendar bytes (main/minor faith in the core) | ~15 | 3 MB |
| Lang | place name in `NameStore` | ~35 | 7 MB |
| Pop | notables' name fields (1.5 × 10 B) | ~15 | 3 MB |
| **Per-settlement total** | | **~1,075** | **~215 MB** |
| Lang | ~2,500 languages × ~3 KB; filters (Bloom, trigram models, morph list) 1.5 MB; sparse exonyms | world | ~10 MB |
| Cul | ~3,000 cultures × 0.5 kB, history, presence grid, town mixes | world | ~3 MB |
| Rel | ~2,000 faiths × ~0.7 kB | world | ~1.5 MB |
| Part 1 world blocks | site raster, claim map, weather, history | world | 150–210 MB |
| **Total** | | | **~380–440 MB**: still fits easily in 8–16 GB |

**CPU** (core-seconds per real second; a game year ≈ 12 s at top speed)

| Work | Cadence | Cost | Core-s per real s |
|---|---|---|---|
| Part 1 total | | | average 1.2–2.0; harvest-season peaks ~3 |
| Cul `Dev` update | yearly review | ~0.4 µs per settlement (≈ 80 ms per game year) | ~0.007 |
| Cul decadal pass, map layer | per culture / yearly | ~10 ms per game year | ~0.001 |
| Rel spread, tension, tithe | yearly review | 1–3 µs per settlement (≤ 0.6 s per game year) | ~0.05 |
| Rel merged calendar | monthly | ~50 ns per settlement | ~0.01 |
| Rel faith passes, pilgrimage, prophets, schisms | yearly | ~10 ms per game year | ~0.001 |
| Lang settlement names | at founding, ≤ ~10,000 a year | 10–60 µs in parallel + 2–5 µs in the merge | ~0.05 (merge share < 0.005) |
| Lang sound changes, wear, borrowing | events / monthly slices / yearly | ≤ ~20 ms per game year | ~0.002 |
| **Total** | | | **average ~1.3–2.1 (16–26 % of 8 cores); harvest-season peaks ~3.5 (~44 %)** |

At load: ~150–210 languages (1–5 ms each), as many faiths (~1 ms) and ~3,000 names: ~0.5–1.5 s.
**Verdict: still fits, with headroom.** The new single-threaded work is tiny (naming merge, sound-change
application to a large language, faith creation); keep them out of the daily tick.

## P2.4 Additions to the canonical key numbers (§4)

| Quantity | Value | Owner |
|---|---|---|
| Year-1 cultures | ~100–150 living (incl. one per nomadic clan, ~12) in ~40–60 families; each dense core → 3–4 sister cultures along watersheds; hidden roots only for families of ≥ 2 cultures | Cul §2.7 |
| Year-1 languages | one per Year-1 culture (~100–150) in ~40–60 families, plus ≤ 40–60 hidden proto-languages; sisters pre-drifted 300–800 years | Lang §5.1 |
| Year-1 faiths | one folk faith per Year-1 culture (~100–150) from ≤ 40–60 proto-faiths; all animist, ancestral, polytheist or henotheist, oral, ethnic or accommodating; every Year-1 shrine belongs to its culture's folk faith | Rel §3.1 |
| Over a long game | cultures ever ~1,000–2,000; languages ~1,000–2,500 (incl. dialects); faiths ~800–2,000 (most extinct) | Cul §6, Lang, Rel |
| Culture split | a group > ~7 foot-days (~200 km open ground) from its heartland splits after ~150–400 years (typically 200–300): RMS `Dev` ≥ 0.22 and ≥ 150 years apart, or ≥ 400 years and RMS ≥ 0.12; big cultures (≥ 40 settlements, ≥ 10,000 people) can split internally; ≤ 1 split per culture per decade; ≤ 1 core + 2 flavour custom changes per culture per decade | Cul §3.3, §3.7 |
| Language split | dialect at the culture split (with `YearsApart` × rate sound changes); own language at distance 0.12 or 300 years after the split, typically 150–300 (≈ 350–600 years after the group left); sound change ~1 per 80 years; ~12 % of core words replaced per millennium; family likeness fades after ~1,000–1,500 years | Lang §5.2–5.3 |
| Assimilation and blending | minority share × (1 − 0.025·factors) a year (≈ 28-year half-life, ~3 generations); flip when > 50 % for 10 years; hybrid after ≥ 60 years with both at 25–75 % | Cul §3.5 |
| Religion pace | conversion 5 % → 50 % in ~60–150 years (Δ = 0.5: ~120), → 90 % in 1–2 more centuries; prophets ~0.1 per century before towns, ~4–6 at Year 300, ~15–25 when urbanised, 70–80 % fizzle; organised faiths from ~Year 150–300; a mid-size organised faith splits every ~100–300 years; `FaithPull` ≤ 0.005 per axis per year | Rel §3 |
| Tithe and clergy | tithe: folk 0–3 %, temple cults 3–6 %, organised 5–10 % of the net harvest (temple reserve released in famine); clergy: 1 household per temple village, ~2–3 % in towns, 4–6 % in cities with great temples and orders | Rel §3.3, §4.3; Set §3.1 |
| Per-settlement bytes | culture 36 B + 3 B in the core; religion ~15 B + 5 B in the core; name 4 B in the core + ~35 B in the name store; notables +10 B each | Cul §6, Rel §5, Lang §6, Set §9.2 |

**Build order:** culture seeding, languages and names belong with step 5 (Year-1 placement: the first map needs
names and a culture layer); `Dev` drift, splits and minorities with step 6 (migration exists); folk faiths and
the merged calendar with step 3–4 (they touch food and labour); spread, prophets, organised faiths and
pilgrimage after step 9 (towns, cities, great temples).
