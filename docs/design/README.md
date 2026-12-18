# Design: people, land, culture and belief

Status (Dec 2026): **designed and reviewed, not yet built.** Seven design documents, written in parallel and then
checked against each other twice by independent reviewers (`review.md`: ~100 mismatches found and fixed, a
performance budget, one merged list of the owner's open questions, the canonical numbers and a build order).

## The whole design in plain words
- **Day one (Year 1 BE):** ~3,000 small farming villages and hamlets (~250,000 people) on the best land, most of
  them in a dozen or so dense cores with a busy heart where the first market will grow, the rest in scattered
  pockets; empty land between. About a dozen **nomadic clans** roam the dry and cold grasslands. No towns yet.
- **People** live as age/sex groups per settlement, not as individuals. Each month people are born, marry, age
  and die: from hunger, cold, disease and, in towns, crowding. **Land is the brake on growth:** young couples
  marry when they can get a holding, so new land means a growing village (~1 %/yr) and full land means none.
- **Food is real:** the weather's harvest (t/ha) minus seed feeds people (~242 kg of grain a year each), animals
  and ale; stores spoil; one bad year can become a famine. Herds live on the weather's grass and die in deep snow.
- **Villages** farm the fields within a walk, clear woodland, build shrines, mills and granaries, and when their land
  is full they send young families away to found **daughter villages** (mostly 3–15 km, sometimes a 60–300 km leap).
  A dense area grows a weekly **market**; a market that draws enough people becomes a **town** (first ones after a
  generation or two); a regional hub with long-distance trade, walls and guilds becomes a **city** (after 1–4
  centuries). Towns and cities kill more people than are born in them and live on migrants from the country.
- **Nomadic clans** follow the grass with the seasons, trade with or raid villages, and either settle down or grow
  into horse-lord powers (politics later).
- **Every people is unique.** A culture is born from its land (which only tilts the odds), its founders, its
  history (famines, floods, raids leave marks) and chance, with coherence rules and an anti-repetition check.
  It sets values, customs, family and inheritance, war or trade, and later what kind of state forms. It has its own
  **generated language** (all names come from it; related peoples sound related; filters keep everything pure
  fantasy), its own **folk faith** that can grow into an organised religion, spread, split into sects and found
  theocracies, and its own **look** (buildings, colours, banner). Groups cut off for centuries become new peoples;
  mixed towns blend them; minorities assimilate.
- **It runs on a home PC:** ~200,000 settlements at most, ~400 MB, about 1.5–2 cores at top speed.

| Document | Covers |
|---|---|
| `population.md` | people: age/sex cohorts, births, deaths, famine, disease, marriage/households, migration, labour, food needs, hooks for other races |
| `resources.md` | the resource catalogue (not where they occur): food, animals, materials, goods, rare fantasy materials; units, production, storage, spoilage |
| `settlements.md` | how hamlets, villages, towns and cities work, grow and change tier |
| `founding.md` | how new settlements are founded, what the world looks like on day one of Year 1 BE, nomadic clans |
| `currency.md` | kinds of money (gift, standard goods, weighed metal, coins, credit), how they appear and spread, coin issuers and their generated coins, debasement, exchange |
| `government.md` | research for M4: ~40 kinds of government in 9 families, what makes each form, how they change, the mapping onto the sim and a first-build list (research, not yet a design) |
| `polities.md` | M4 slice 1 design: how realms form from central places, the 11 kinds, rulers and succession, vassals and loyalty, stateless land, nomad tributaries |
| `review.md` | the two reviews: issues fixed, performance budget, **the owner's open questions**, canonical numbers, build order |

The rest of this page is the shared brief every document was written to: the owner's decisions, the facts,
vocabulary and units they all use.

## The game (fixed)
- **Player-free** fantasy-medieval (D&D-like) civilisation sim in Unity. You watch; nothing is scripted.
  Villages grow procedurally into towns, cities, kingdoms and republics from conditions and triggers.
- **Realistic** economy, resources, population, manpower, war, travel times. Technology stays medieval forever.
- **Time** runs hour by hour from Year 1 BE (Beginning Era). 24 h day, 365-day year, 12 months (names later).
  The game starts Month 4 day 1 (spring). Speeds up to 1 month per real second (a year in ~12 s, a century in ~20 min).
- **Owner's decisions (Dec 2026):**
  - **Humans only for now**, but every mechanic must take per-people parameters (lifespan, fertility, maturity
    age, preferred biomes, diet) so elves, dwarves, halflings, orcs etc. can slot in later without redesign.
  - **Resources are grounded medieval, plus a few rare fantasy materials** (e.g. mithril, adamantine). No magic.
  - **Start (Year 1 BE): scattered small settled villages** — the great majority of people live in villages on
    good land, and empty land between them fills over centuries by daughter settlements spreading out.
  - **Plus nomadic clans (owner's clarification):** now and then a **nomadic clan** appears — herders, steppe
    horse lords, desert camel-tribes, forest hunter bands. They roam with their herds (seasonal migration between
    pastures), raid or trade with villages, and may in time **settle down** (become villages) or, as horse lords,
    grow into a power that conquers settled land (hook for later politics). They are rare compared with villages.
  - **Realistic pace**: first towns after a generation or two, first kingdoms after 1–3 centuries.

## Culture, language and religion (owner's decisions, Dec 2026)
| Document | Covers |
|---|---|
| `culture.md` | the culture model: what a culture is, how it is born from land and history, drift/split/blend, how it shapes behaviour, law and which kind of state forms, and how it looks on the map |
| `language.md` | generated languages and naming (people, places, cultures, faiths), language families that split and blend with their cultures |
| `religion.md` | faiths as their own system: born from cultures, spreading across them, sects and schisms, holy places, clergy, theocracies |

- **Culture comes first.** Cultures exist from Year 1 in villages and nomad clans, long before any state. Chiefdoms,
  kingdoms, republics, theocracies form later *out of* cultures and carry their character.
- **Every culture unique, never "desert faction A again".** Two villages born in the same kind of desert must grow
  into clearly different peoples. Environment gives tendencies (weights), never fixed outputs; founder effects,
  chance and history (famines, floods, raids, migrations, contact) do the rest. But **coherent, not silly**:
  traits must make sense together and with the land and history that produced them.
- **Pure fantasy**: no real-world cultures, names, languages or religions as templates or echoes. Everything is
  built from environment, history and procedural generation. (Designers may use real anthropology, linguistics and
  history of religion as research for the *mechanisms*.)
- **Culture shapes all four:** names and language; beliefs and religion; the look on the map (buildings, colours,
  banners); behaviour and government (laws, inheritance, family, war vs trade, what kind of state it becomes).
- **Change: drift, split and blend.** Cultures drift with their land and history, split into daughter cultures when
  groups are apart for generations, and blend or assimilate when peoples mix, trade or conquer.
- **Religion is its own system**, born from cultures but able to spread across them, split into sects and found theocracies.
- **Decided after the reviews (Dec 2026):** ~100–150 small peoples on day one (in ~40–60 families); **all dark
  customs allowed** — slavery, feud, castes, and the darkest (human sacrifice, head-taking, retainer burial, infant
  exposure), kept rare and tied to their causes, with a world setting to switch the darkest off; the **plague-like
  pandemic is on** once long-distance trade exists (world setting to switch off).
- **All other questions answered (Dec 17, 2026)** — see `review.md` §3 and `currency.md` §14; most as recommended.
  The owner's own answers: neighbouring regions of one people become **regional branches** that stay close (like
  several duchy-peoples of one stock), and only groups that move far away and lose touch become very different
  peoples; **gender roles per culture** (land tilts, history decides); **every kind of faith** can exist from
  Year 1, pantheons the most common. Money: real coins with weight and purity, generated coin pictures, gold
  coins late, no paper money, no fantasy metals as money.
- Shared records (sketch; the docs refine): `Culture` (id, name, parents, birth year, hearth, traits, language id,
  main faith id, style seed), `Language` (id, parent, phonology, lexicon seed), `Faith` (id, parent, founder culture,
  tenets, holy sites). Each settlement/clan stores a main culture id and faith id plus at most one minority of each
  with its share (memory: ~200,000 settlements). Cultures may number in the thousands over a long game.

## The world (exists now)
- 8,192 × 4,096 km, latitude 67°N (top) to 30°N (bottom). Unity units are km (x east, z north).
- Land ≈ 10.8 million km² (about Europe's size). By biome (km²): grassland 3.25 M, temperate rainforest 1.82 M,
  temperate forest 1.26 M, boreal forest 1.17 M, Mediterranean 1.04 M, savanna 0.67 M, desert 0.59 M,
  tundra 0.33 M, subtropical forest 0.27 M, alpine 0.19 M, glacier 0.17 M, lakes 0.14 M, beach 0.06 M,
  wetland 0.04 M. Biome enum: Ocean, Lake, Glacier, Tundra, BorealForest, TemperateForest, TemperateRainforest,
  Grassland, Steppe, Mediterranean, Desert, SubtropicalForest, Savanna, Wetland, Alpine, Beach.
- Climate: the great continent's middle is France → Poland-like; its east (~56°N) East-Asian with summer monsoon;
  the far north is tundra/taiga; a North-African desert (Tunis-like coasts, Saharan core) in the south.
- Rivers with discharge (m³/s), lakes, coasts. 1 km heightmap.
- **Travel** (km/day on open flat ground, 8 hours on the move): foot 30, horse 50, relay courier 120, wagon 22,
  army 18, sailing ship 120 (24 h/day). Terrain multiplies distance (forest ×1.5–1.9, wetland ×2.5, desert ×1.35,
  glacier ×3.5, hills/altitude penalties). Code: `Assets/Scripts/Core/Travel.cs`.

## Weather and crops (exists now — the population and economy read these)
Engine-free C# in `Assets/Scripts/Core/Weather`, on a **16 km grid (512 × 256 cells, ≈ 42,000 land cells)**,
stepped daily:
- Per cell, daily: mean/min/max temperature, rain/snow (mm), snowpack, soil water (0..capacity, mm), rain in the
  last 30 days vs normal, `Pasture` (0..1 grass growth, ~2-week average), `Stress` (0..1 plant thirst).
- **Crops** per cell (`CropModel`): one grain regime per cell chosen from climate —
  `WinterGrain` (wheat/rye, sown autumn), `SpringGrain` (barley/oats, sown spring), `SummerGrain` (millet/rice,
  monsoon) or `None` (too cold / too dry). Each season gives a harvest event with **gross yield in t/ha**
  (normal ≈ 0.6–1.0 t/ha; base 0.95/0.75/0.9 × biome fertility), the local `NormalYield` (running average), and the
  cause (`Good, Drought, Frost, Winterkill, Heat, Waterlogged, HarvestRain, ShortSeason, NotSown`). Harvest falls
  ~late summer (winter grain ~day 200–230, spring grain later, monsoon grain autumn). Seed must be kept back from
  the gross yield. Settlements will read the yield of their cell(s); the crop model is a per-hectare index.
- Fertility by biome: grassland 1.15, steppe 1.1, temperate forest 1.0, subtropical 0.95, Mediterranean 0.9,
  rainforest 0.85, savanna 0.85, wetland 0.8, boreal 0.7, desert 0.45 (oases/irrigation only), alpine 0.4, tundra 0.3.

## Scale and performance (hard constraints)
- Realistic end-state population: Europe-like densities → **tens of millions of people, up to ~100,000–200,000
  settlements**. Year 1 starts far smaller (a few thousand villages).
- It must run on a home PC at up to ~30 game days per real second. So: **no individual-person agents**.
  People are **cohorts per settlement**; optional **named notable people** (founder, headman, lord, guild master)
  are a thin layer on top for history and later politics.
- Update cadence guideline: production/consumption/stocks **daily** (cheap arithmetic), demography **monthly**
  (births/deaths/ageing per cohort), decisions (found a village, change tier, build something) **monthly or
  yearly** with seeded randomness. Every per-settlement update must be O(cohorts + resources), no searches over
  the whole world inside daily ticks. Spatial queries (neighbours within a day's walk) use a grid index.
- Deterministic: all randomness from seeded RNG streams so a world replays the same.
- Code target: engine-free C# in `Assets/Scripts/Core` (netstandard2.1, C# 9), Unity only draws.

## Shared vocabulary and units (use these exact names)
- **Settlement** — a place where people live: id, position (km), tier, cohorts, households, land use (ha by use),
  stocks (resource → amount), buildings/institutions, parent settlement (who founded it), market town it uses.
- **Tiers**: `Hamlet`, `Village`, `Town`, `City`. (A temporary `Camp` is allowed for founding parties, herders or
  miners.) Tier is about **function** as well as size; `settlements.md` defines the rules.
- **Households** are the unit of farms and families (≈ 5 people on average); cohorts are the unit of demography.
- **Food**: kilograms of grain-equivalent and kcal. 1 kg wheat ≈ 3,300 kcal; the population doc fixes needs by age/sex/work.
- **Land**: hectares (ha). 1 km² = 100 ha. A 16 km weather cell = 25,600 ha.
- **Labour**: worker-days. **Distances**: km and travel-days (from `Travel.cs`).
- **Value**: a reference price per resource in **pennies (silver, d)**, 12 d = 1 shilling, 240 d = 1 pound; real
  prices later come from markets (economy milestone). Use them for relative worth only.
- **Resource ids**: lowercase snake case (`wheat`, `rye`, `iron_ore`, `wool`, `mithril_ore`).

## How every design doc is written
Concrete and implementable: rules with numbers and formulas, grounded in real medieval data (with sources),
data structures sketched as C# fields, the update cadence and cost, how it reads the weather/crops/travel
systems, what it exposes to the other docs ("Interfaces"), and open questions. Plain language for the summaries.
