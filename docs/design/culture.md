# Culture (design)

> **Build status (Dec 18, 2026, first build).** Code: `Assets/Scripts/Core/Culture/CultureData.cs` (axes, themes,
> the 14 core slots in full and ~110 flavour customs with gates, rules, synergies and memory links), `Culture.cs`
> (birth pipeline, look, effects, few-words summary), `Core/Settlements/SettlementSim.Culture.cs` (Year 1, drift,
> decade pass, splits, minorities, events). **Built:** §1.2–§1.4, §2.1–§2.7 (themes with anti-sameness, customs by
> weight with hard rules and the axis-contradiction bar, the distinctiveness re-rolls for unrelated, sibling and branch
> cultures, 2–5 pre-Year-1 legends); §3.2 drift (three-scale shared noise, contact with ≤ 12 same-culture neighbours
> within 60 km, heartland and land pulls, minority and faith pulls) with `SepYears`; the decade pass (re-centre,
> memory decay, memory-opened customs of §3.7 step 2, extinction); §3.3 splits by rules A/B on separated groups,
> branch if within ~10 days of the main body, else a daughter people; §3.5 minorities from migrants and refugees,
> assimilation and flips; §2.6 events (famine, epidemic, drought harvest, raided, raid won, frontier leap) with
> legends; §4.1 effects: founding eagerness, leap share, fission, kin aid, sell share, raids, migration, reserve
> months, clearing, water purity, walls before temple; §5 map hue, silhouette and a banner description. **Not yet:**
> internal splits of large bodies, hybrids, prestige, fit-based custom change, innovations and their diffusion, loss,
> boundary markers, revival, faith rules acting on customs, the custom feedback on values, the marriage, household,
> fertility, diet, craft and herd effects, politics hooks, exonyms, and the culture map layer and card (UI).

Part of the people/resources/settlements design set. Read `README.md` first (shared facts, units, vocabulary,
the owner's culture decisions). This document owns **what a culture is, how a new culture is born from land,
founders, history and chance, how cultures drift, split, blend and assimilate, how culture changes behaviour, law
and the kind of state that forms, and how a culture looks on the map.** It plugs into the records of
`settlements.md` (`SettlementCore.Culture`), `founding.md` (Year 1, daughters, nomad clans) and `population.md`
(households, marriage, migration, notables), and defines the interface that `language.md` and `religion.md` read.
It does not design phonology, naming rules or faith mechanics.

---

## 0. Summary (plain language)

- **A culture is a people's shared way of life**, held by groups (settlements and clans), never by individual
  people. Each culture is one compact record: **16 value sliders** (equal ↔ ranked, peaceable ↔ warlike, rooted ↔
  roving…), **2 themes** (what the people's life turns around: the wells, the horse, salt, the ancestors…),
  **14 core customs** (descent, marriage, inheritance, land, leadership, law, war, hospitality, burial…), **4–8
  flavour customs** (festivals, food, taboos, crafts, dress), a **look** (houses, colours, banner), a **memory** of
  what happened to it, and links to its language, faith and parents.
- **A new culture is cooked from four ingredients.** The **land** tilts the odds (herders lean to honour and
  revenge, oasis farmers to sharing and strict rules, sea coasts to trade) but never decides. The **founders** add
  their own random variation. **History** leaves marks (a famine leaves a food taboo, raids leave walls and warrior
  bands). **Chance** does the rest. **Coherence rules** stop nonsense (no seafaring customs 500 km inland, no
  sacred king among a fiercely equal people) and an **anti-repetition rule** forces each new culture to differ
  clearly from its neighbours and from other cultures in the same kind of land.
- **Day one:** the ~3,000 Year-1 villages and ~12 nomadic clans form **~100–150 cultures in ~40–60 families**
  (sister peoples of each dense core, lone peoples in far pockets, one culture per clan). Each starts with a short
  invented backstory (2–5 "legends" from its land's hazards).
- **Change:** every settlement carries a small private offset from its culture's average. Offsets wander slowly,
  lean toward what the local land favours, jump at famines, raids and floods, and are pulled back by contact with
  the culture's heartland. **A group cut off for ~150–400 years** (more than ~7 days' walk from the heartland)
  becomes a **daughter culture** with its own name, customs and banner. Mixed trade towns and conquests produce
  **hybrids**; small minorities **assimilate** in about three generations; innovations (writing, coinage, guilds,
  mounted warfare…) **spread along contacts**, faster from prestigious peoples.
- **Culture drives behaviour** through ~30 cached multipliers around 1.0: how eagerly villages found daughters,
  marriage age and household form (which set land pressure), herding vs farming, diet and food taboos, trade vs
  raiding, revenge, crafts, building priorities, and later **which kind of state forms** (chiefdom, kingdom,
  republic, theocracy, clan confederacy, horse-lord rule, city league) and how rulers succeed.
- **Look on the map:** each culture derives an architecture family (materials from the land, forms from the
  culture), a palette, a generated banner and an icon silhouette. Daughter cultures "difference" their parent's
  banner; hybrids combine two.
- **Cost:** ~36 bytes per settlement (plus the minority id and share already in `SettlementCore`) and ~0.5 kB per culture; a yearly O(16 × neighbours) step per settlement
  and a decadal pass per culture. Under 100 ms CPU per game year at 200,000 settlements.

---

## 1. What a culture is

### 1.1 Grain: per group, not per person
Cohorts carry no culture. A **settlement or clan** has a **main culture** (`SettlementCore.Culture`, already in
`settlements.md`) and **at most one minority culture with its share** (README); Towns and Cities may keep up to 4
(sparse side table). Each settlement also keeps a **local offset `Dev`** on the 16 value axes: how its people
differ from their culture's average. The culture's own values are the population-weighted mean of its members
(re-centred each decade), so the `Culture` record is "the standard" and `Dev` is "the local accent". Customs and
themes live only on the `Culture` record; local differences in custom show up when a group splits off (§3.4).

### 1.2 The 16 value axes
Stored as `sbyte` −127…127 → −1…+1. 0 means "ordinary for this world". Environment pulls are capped at ±0.35 per
axis, so founders and history always matter more than the land.

What pushes each axis is in §2.2 and §2.6; what each one changes is in §4.

| # | Axis | −1 means | +1 means | # | Axis | −1 means | +1 means |
|---|---|---|---|---|---|---|---|
| 1 | `Hierarchy` | equal; first among equals | ranked; lords and commoners | 9 | `Piety` | worldly | devout |
| 2 | `Kinship` | civic: village first | clan: lineage first | 10 | `Mobility` | rooted | roving |
| 3 | `Martial` | peaceable | warlike | 11 | `Gender` | women hold public authority | men do (0 = shared) |
| 4 | `Commerce` | self-sufficient | mercantile | 12 | `Property` | held in common | private, saleable |
| 5 | `Tradition` | innovating | keeps the old ways | 13 | `Display` | frugal, hoarding | lavish feasting |
| 6 | `Openness` | closed | welcoming, intermarrying | 14 | `Tightness` | loose, tolerant | strict, deviance punished |
| 7 | `Honour` | conscience and law | honour, shame, revenge | 15 | `Wildness` | tamers of the wild | keepers of the wild |
| 8 | `Collective` | individual households | communal sharing | 16 | `Learning` | oral, practical | lettered, record-keeping |

Research anchors (mechanisms only): plough agriculture and men-led public roles (Alesina, Giuliano & Nunn);
herding and a culture of honour and revenge (Nisbett & Cohen; Cao et al.); paddy-style collective water work and
interdependence (Talhelm et al.); threats such as war, epidemics and food scarcity → tighter norms, while natural
hazards as such did **not** predict tightness (Jackson, Gelfand & Ember 2020); intensive kinship vs civic ties
(Schulz et al. 2019); pathogen load and collectivism (Fincher et al. 2008).

### 1.3 Themes (the cultural focus)
Every culture has a **primary and a secondary theme**: what its life, art and ritual turn around. Themes are the
main tool against "oatmeal" sameness: they tie customs, banner charge, palette, festival, sacred animal, craft,
name motifs and faith symbols into one recognisable story. 32 themes:

| Theme | Likely where / when | Pulls (×3 weight) |
|---|---|---|
| `Wells` | arid, oasis, drought memory | water law, water taboo, well-shrine, rock tombs |
| `River` | navigable river, floodplain, flood memory | water burial, flood rite, boat building |
| `Sea` | coast with harbour | ship raids, sea burial, salt fish, dyeing |
| `Rain` | monsoon, crop risk | rain festival, rain-maker leadership |
| `Sun`, `Stars`, `Storm`, `Ice` | open sky (steppe, desert), cold | calendar reckoning, sky burial, omen leadership |
| `Hearth` | cold, long winters | "fire must not die", midwinter fires, stem household |
| `Mountain` | relief, alpine | stone craft, rock tombs, ambush, tower houses |
| `Grove` | forest | sacred-grove taboo, woodcarving, exposure in trees |
| `Hunt` | forest, tundra, hunter bands | hunt test, game honour, furs |
| `Horse` | steppe/grassland herders | mounted archery, horse breeding, bride-wealth in horses |
| `Herd` | any pastoral | bride-wealth in livestock, herd festival, fermented milk |
| `Grain` | fertile farmland | first-sowing rite, harvest home, granary feast |
| `Salt` | `SaltCoast`, salt flats, brine | salt craft, salt-oath, burial in salt |
| `Forge` | ore nearby, mining | metalwork craft, iron in rites |
| `Loom`, `Clay` | settled farming | patterned weaving, painted pottery |
| `Ancestors` | high `Kinship`, sedentary | ancestor house, house-floor burial, genealogists |
| `Oath` | high `Honour` or `Commerce` | oath-helpers, guest-friendship, blood-brotherhood |
| `Feast` | high `Display`, plenty memory | competitive feasting, great giving |
| `Wall`, `Blade` | danger, raid memory | hill refuges, age-set warriors, champions |
| `Road`, `Scales` | trade routes, markets | fair days, coin, guest right, tolls |
| `Mask`, `Song`, `Word` | `Piety`, oral or lettered tradition | ritual masks, epics, scribal tradition |
| `Wings`, `Serpent`, `Bone` | any (rarer, base weight 0.5) | omen-birds, serpent shrines, bone ancestor houses |

`w(theme) = base × env × exp(Σ affinity·axis) × history × (1 − 0.6·f)`, where `f` is the share of living
cultures within 1,000 km that already have it as **primary**. Primary themes change only at splits and hybrids;
secondary themes may change by history (~5% per decade when a matching memory is strong).

### 1.4 Customs
Customs are discrete practices from a data table (`Data/Culture/customs.json`). Each row has: slot, base
weight, axis affinities (weight × exp(Σ kₐ·vₐ)), environment gates and weights, theme links, `Requires`,
`Excludes`, `Synergies`, memory triggers, optional **parameter** (species, resource, colour, month), an
innovation flag, and **effects** on the behaviour multipliers (§4). Descriptions can vary by environment (a
"lot-drawn strips" custom reads "water turns drawn by lot" in an oasis).

**Core slots — one custom each (90 customs).** "Likely" lists weight boosts; "needs/excl." are hard rules.

**A. Descent (4)**
| Custom | Likely | Needs / excl. | Effect |
|---|---|---|---|
| Father's line | `Gender`+, herding ×2 | — | heirs through sons; patronymic names (language.md) |
| Mother's line | `Gender`−, long male absence (sea trade, far wars) | herding ×0.5 (cattle erode mother-line descent: Holden & Mace) | heirs through daughters/sister's sons; women hold land |
| Both lines | `Kinship`−, `Commerce`+ | — | all children inherit; house names |
| Chosen line | `Openness`+, `Kinship` mid | — | members pick a parent's lineage; flexible, fission ×1.1 |

**B. Residence after marriage (5)**: *with husband's kin* (father's line ×4); *with wife's kin* (mother's line ×4;
far-away/external war ×2 — Ember & Ember); *new household* (`Property`+, open land; needs nuclear or stem
household); *with mother's brother* (needs mother's line); *either* (`Openness`, `Mobility`).

**C. Marriage form (6)**: *strict monogamy*; *monogamy with secondary wives of rank* (`Hierarchy`+); *several wives
for the wealthy* (`Hierarchy`+, bride-wealth, herding; effects: +6% men never marry, women marry 1.5 yr younger,
men 3 yr older, raid propensity ×1.15); *sisters wed one man* (`Kinship`+); *brothers share one wife* (needs
scarce land: mountain/cold and `Property`+; very rare; households per couple 0.7, keeps holdings whole); *easy
divorce and trial marriage* (`Kinship`−, `Gender` ≤ 0).

**D. Marriage payment (7)**: *bride-wealth in livestock* (needs herds; herding ×3; men marry +2 yr; raid ×1.1
when herds short); *bride-wealth in goods or silver* (`Commerce`+); *bride service* (groom works for in-laws;
`Hierarchy`−, forest/hunters); *dowry* (plough farming, monogamy, `Property`+, `Hierarchy`+; +2% women never
marry in poor years); *gift exchange between families* (`Collective`+); *exchange of kinswomen* (`Kinship`+, small
groups); *none, free choice* (`Openness`+, `Kinship`−). Bride-wealth is the commonest form in the world
ethnographic record (Baker, Bulte & Weisdorf).

**E. Marriage rule (5)**: *cousins preferred* (`Kinship`+; women marry 1.5 yr younger; minorities assimilate
×0.6); *marry outside the clan* (alliances; intercultural marriage ×1.3); *marry outside the village* (brides move;
founding.md `KinLink` half-life ×1.5); *marry within one's rank* (`Hierarchy`+); *free choice* (`Kinship`−;
assimilation ×1.3).

**F. Household (4)** — sets `HouseholdsPerCouple` and marriage elasticity for `population.md` (§4.1):
*nuclear* (1.0; needs new-household or either residence); *stem: one heir couple stays* (0.85; +4% never
married); *joint: brothers' (or sisters') families together* (0.6; tolerates crowding); *longhouse of a lineage*
(0.5; `Collective`+, forest or cold).

**G. Inheritance of land (7)**: *equal among sons*; *equal among all children* (both lines/`Property`+);
*eldest takes all* (founding eagerness ×1.25, more labourers); *youngest keeps the hearth* (elders leave early;
founding ×1.15); *held by the lineage* (no inheritance of land, use rights; needs `Property` ≤ 0.2); *heir chosen
by family council* (`Learning`, `Hierarchy` mid); *sister's son* (needs mother's line). Partible customs:
holdings fragment, pressure tolerance +0.08, founding ×0.85; politics: realms may be divided among heirs.

**H. Land tenure (6)**: *household freehold* (`Property`+); *commons re-allotted every few years* (`Collective`+,
`Property`−; fewer landless smallholders); *lineage land*; *held from the headman* (`Hierarchy`+; tribute
acceptance +0.2); *temple land* (`Piety`+, needs a temple; clergy ×1.3); *strips (or water turns) drawn by lot*
(`Collective`+, `Tightness`+; eases rotation changes in `resources.md`).

**I. Leadership (8)**: *hereditary headman*; *council of elders*; *elected by householders*; *acclaimed by the
warriors/riders* (`Martial`+, `Mobility`+); *chosen by lot*; *chosen by omen or priests* (`Piety`+); *rotation
among lineages*; *proven by contest or trial* (`Honour`+). Strongest single input to the polity leaning (§4.2).

**J. Law (8)**: *compensation and blood-price*; *feud and vengeance* (needs `Honour` ≥ 0.2; fission ×1.4,
vengeance +0.3); *oath-helpers swear for the accused*; *trial by ordeal* (`Piety`+, `Tightness`+); *judgement of
the open assembly* (`Hierarchy`−; fission ×0.8); *judgement of the chief*; *written code and judges* (needs
`Learning` ≥ 0.3 and the scribal innovation); *shaming and exile* (`Collective`+, `Tightness`+).

**K. War custom (9)**: *raiding for herds and plunder*; *champions' duels* (`Honour`+); *hill refuges and
palisades* (raid memory; palisade build priority ×2); *mounted archery* (needs horses in range: steppe, grassland,
pastoral ≥ 0.4); *shield-wall levies* (farmers, `Collective`+); *ambush and skirmish* (forest, mountain);
*captive-taking* (`Hierarchy`+, `Martial`+; uses `population.md` `ExtractGroup(…, Captives, …)`); *age-set warrior
bands* (levy ×1.1); *ship-borne raids* (needs coast + boats).

**L. Hospitality (5)**: *sacred guest right* (strangers fed and protected for a set number of days, parameter
1–9; arid ×2, `Commerce`+;
trade affinity +, caravans); *lifelong guest-friendship* (`Honour`, `Commerce`); *strangers must be vouched for*
(`Openness`−, epidemic memory; immigrants assimilate ×0.7, refugees ×0.6); *tolls and inspection at the gate*
(`Commerce`+, `Hierarchy`+); *common guest-house* (`Collective`+).

**M. Burial (9)**: *family graves in the earth*; *mounds for the great* (`Hierarchy`+, `Display`+); *cremation*
(needs woodland; epidemic memory ×2); *given to the sky* (`Wildness`+, mountain/cold/arid, wood scarce); *given to
the water* (river, lake or sea; flood memory ×2); *bones kept in an ancestor house* (`Kinship`+); *sealed rock
tombs* (mountain or arid rock); *beneath the house floor* (`Kinship`+, sedentary); *laid in the salt* (needs salt
flats; `Salt` theme; rare).

**N. Coming of age (7)**: *ordeal of endurance*; *hunt or herd test*; *age-set initiation* (enables age-set
warriors); *craft masterpiece*; *wandering year* (migration 15–24 ×1.2); *adult name taken* (language hook);
*vigil for an omen* (`Piety`+).

**Flavour pools — 4–8 per culture, at most 2 per pool (~100 base customs, ~300 with parameters).**

| Pool | Customs | Mechanical effect |
|---|---|---|
| **O. Festivals & calendar (16)** | first sowing · harvest home · midwinter fires · return of the sun · welcoming the rains · flood rite · herd moving · shearing feast · days of the dead · moon reckoning · star reckoning · year of renewal (debts forgiven every N-th year, parameter 5–12) · fair days · games of strength · lean-month fast · founder's day | festival month → wedding and conception season tweaks; 2–8 work days lost per year; feast food use — all through the one merged calendar of `religion.md` §4.2 (this pool owns the customs and their sizes) |
| **P. Feasting & exchange (8)** | competitive feasting · great giving (status by giving wealth away) · gift-debt chains · communal granary feast · feasts of merit (rank bought by feasts) · hoarding is shameful · a full store is honour · wedding feasts of many days | `ReserveMonths` −1…+2; 0–10% of a good harvest's surplus feasted; `Hierarchy` feedback |
| **Q. Food & drink (16)** | ale culture · fruit-wine culture · mead · fermented milk · cheese-making · flatbread hearth · porridge · dried/smoked fish · salt-meat curing · milk-and-blood herder fare · spiced dishes · meatless days · communal bowl · hunter's meat honour · oil-press culture · date and dried-fruit culture | ±5–10 points between `resources.md` `DietGroup`s; which drink grain goes to (`ale`, `mead`, `kumis`, `wine`) |
| **R. Taboos (14, param.)** | species X not eaten · seed grain sacred · sacred grove not cut · water must not be fouled · the fire must not die · no iron in rites · the dead not named · no travel at night · the left hand unclean · twins sacred · strangers barred from the shrine · warriors purified after battle · land never sold · no lending at interest | food bans (species/resource ids); seed release later in famine; protected woodland +1 ha/hh; water purity: `Sanitation` +0.1 (≈ −3 % town deaths); land market off; trade penalty |
| **S. Craft speciality (16)** | patterned weaving · dyeing (colour X) · painted pottery · metalwork · woodcarving · masonry · leatherwork · felt-making · horse breeding · boat building · goldwork and gems · basketry · brewing · glass · parchment and books · salt-making | +15% output for matching `resources.md` recipes; export pull; style ornament |
| **T. Dress & ornament (12, param.)** | tattoos · body paint · hair codes · head coverings · rank colours · heavy jewellery · ritual masks · felt or hide coats · light wraps · furs · clasped mantles · embroidered sleeves | identity markers (§3.7); portraits/units later |
| **U. Social institutions (23)** | age-sets · blood-brotherhood · fostering children with allies · debt-bondage · slavery of captives · hereditary craft castes · head-taking and trophies† · retainer burial† (servants or captives follow a great leader into death) · exposure of unwanted infants† · women's council · keepers of lineages · oral epics · **scribal tradition*** · ritual sports · sacred kingship · household shrines · oracles · duels for honour · sanctuary in shrines · **mutual-aid brotherhoods*** · **coin and weights*** · **written law*** · hired guard companies | various (§4); * = innovations (§3.6); † = darkest customs (owner: allowed, Dec 2026; world setting can switch them off): head-taking raises `RaidPropensity` and outsiders' dread; retainer burial kills 2–20 people at a leader's death (servants first, captives if `slavery of captives`); infant exposure raises infant deaths in hungry years (×1.5 at N < 0.9) and can skew the sex ratio (daughters) |

Further innovations (spreadable, §3.6): three-field rotation, heavy plough, mounted warfare, stone masonry,
watermill building, sea-going ships, fair circuit. Which of these are economic techniques with their own rules is
`resources.md`'s call; culture only governs **who adopts them when**.

**Combinatorics.** The core slots alone give 4×5×6×7×5×4×7×6×8×8×9×5×9×7 ≈ 1.3 × 10¹¹ combinations; exclusions
cut this to roughly 10⁹ coherent ones, before themes (32 × 31), flavour picks and 16 continuous axes. Mathematical
variety is cheap; **perceived** difference comes from themes, signature customs and the anti-repetition rule
(§2.5) — Compton's "10,000 bowls of oatmeal" warning.

### 1.5 Identity, memory and style
- **Identity:** name and demonym (from `language.md`), `LanguageId`, main `FaithId`, `FamilyId` (root ancestor), `GroupId` (the people it is a regional branch of, §3.4a),
  parents, birth year, hearth, origin kind, `People` (humans now; races later).
- **Memory:** 12 decaying counters (half-life 80 years ≈ three generations): `Famine, Epidemic, Flood, Drought,
  HardWinter, Raided, RaidWon, Conquered, Plenty, TradeBoom, Isolation, Pioneering`. Severe events also create a
  permanent **legend** record (id, year, kind, place) for chronicles, names and myths.
- **Heritage list:** the last 8 abandoned customs (for revival, §3.7).
- **Style:** the `CultureStyle` record (§5).

---

## 2. Birth of a culture: the dynamic template

### 2.1 Inputs
1. **Environment profile** (`EnvProfile`, 16 bytes) of the hearth (or the splitting group's members,
   population-weighted): `Arid, Cold, WarmWet, Forest, Open, Mountain, Coast, River, Oasis, Floodplain, CropRisk,
   Richness, Pastoral, Isolation, Frontier` plus crop regime shares and `Lifestyle` (`Sedentary`,
   `PastoralNomad`, `ForagerBand` from `population.md`). Read from `founding.md`'s site raster (`features`,
   `pastoral`, `crop_risk`, `site_score`), biome, climate and the culture presence grid (§6).
2. **Parent(s)**: none (Year-1 family root, emergent nomad clan), one (split) or two with shares (hybrid).
3. **History**: the splitting group's memory counters and legends.
4. **Seeded RNG**: `Rng.For(worldSeed, Stream.Culture, newCultureId, birthYear, purpose)`.

### 2.2 Environment pulls (design values; each scaled by the feature's 0..1 strength; sum capped ±0.35)

| Feature | Axis pulls | Custom/theme weights |
|---|---|---|
| Plough grain on open land | `Gender` +0.20, `Property` +0.10 | dowry, nuclear/stem households, father's line |
| Monsoon/wet grain | `Collective` +0.20, `Tightness` +0.10, `Hierarchy` +0.05 | lot-drawn strips, rain festival, `Rain` |
| Oasis/irrigation | `Collective` +0.20, `Hierarchy` +0.10, `Tightness` +0.10, `Display` −0.10 | water taboo, guest right ×2, `Wells` |
| Pastoral herding | `Honour` +0.25, `Martial` +0.15, `Kinship` +0.15, `Gender` +0.10, `Mobility` +0.35 (nomads) / +0.10 (settled) | bride-wealth in livestock ×3, raiding, feud, `Herd`/`Horse` |
| Forager band | `Hierarchy` −0.20, `Collective` +0.15, `Wildness` +0.25, `Mobility` +0.25 | bride service, hunt test, `Hunt` |
| Forest ≥ 60% | `Wildness` +0.15, `Hierarchy` −0.05 | sacred grove, woodcarving, longhouse, `Grove` |
| Coast with harbour | `Commerce` +0.15, `Openness` +0.15, `Mobility` +0.05 | boats, sea burial, ship raids, `Sea` |
| Navigable river | `Commerce` +0.10, `Openness` +0.10 | water burial, flood rite, `River` |
| Mountains | `Tradition` +0.15, `Openness` −0.15, `Honour` +0.10, `Kinship` +0.10 | rock tombs, ambush, masonry, `Mountain` |
| Cold (long snow cover) | `Collective` +0.10, `Display` +0.05, `Tightness` +0.05 | midwinter fires, furs, `Hearth`, `Ice` |
| Warm and wet (disease load) | `Tightness` +0.10, `Openness` −0.10, `Collective` +0.10 | purity taboos |
| High crop risk | `Tightness` +0.15, `Collective` +0.10, `Piety` +0.05, `Display` −0.10 | seed grain sacred, full-store honour |
| Rich, stable land | `Display` +0.15, `Hierarchy` +0.05, `Openness` +0.05 | feasting, mounds, `Feast`, `Grain` |
| Isolation (no other culture within 300 km) | `Tradition` +0.15, `Openness` −0.10 | — |
| Dangerous frontier (other culture or nomads within 100 km, raids) | `Martial` +0.15, `Tightness` +0.10, `Collective` +0.05 | hill refuges, age-sets, `Wall` |

The last row follows Turchin's idea that cohesive, expansive peoples form on sharp frontiers between very
different ways of life. Floods and other natural hazards do **not** push `Tightness` (Jackson, Gelfand & Ember
found no link); they push reverence and ritual instead (themes, rites, burial).

### 2.3 Pipeline (≈ 50 µs per new culture)
1. **Axes.** `v = clamp(parent + envPull − parentEnvPull + historyPull + ε)`; ε is correlated noise
   `σ·L·z` (z standard normal, L the Cholesky factor of the correlation matrix below). σ = 0.40 for a family root
   or a far pocket, 0.20 for a Year-1 sister, 0.35 for an emergent nomad clan, 0.05 for a split (the group's real
   drift is already in its `Dev`), 0.08 for a hybrid.
   Correlations (soft, projected to the nearest positive-definite matrix at load): `Tradition`–`Tightness` +0.4,
   `Openness`–`Commerce` +0.4, `Honour`–`Martial` +0.4, `Collective`–`Property` −0.5, `Openness`–`Tightness` −0.3,
   `Honour`–`Kinship` +0.3, `Hierarchy`–`Display` +0.3, `Mobility`–`Property` −0.3, `Kinship`–`Openness` −0.2,
   `Learning`–`Tradition` −0.2, `Piety`–`Tightness` +0.2, `Hierarchy`–`Gender` +0.15.
2. **Themes**: primary, then secondary (≠ primary), by §1.3 weights.
3. **Core customs** in dependency order: Descent → Residence → Household → Marriage form → Payment → Rule →
   Inheritance → Tenure → Leadership → Law → War → Hospitality → Burial → Coming of age. Weight
   `w = base × exp(Σ kₐvₐ) × env × theme(×3) × synergy(×1.5 per chosen partner) × parentBias × rarity × faithRule`,
   zero if a hard rule fails. `parentBias` = ×4 for the parent's custom (heritage), `rarity` = `max(0.3, 1 − 1.5·f)`
   with `f` the share of cultures in the same biome class holding it (anti-monoculture); `faithRule` applies the
   parent culture's main faith's `CustomRules` (`religion.md` §2.6: favour ×2, ban 0, require → picked if legal;
   1 for Year-1 roots and nomad emergences, whose faith is generated afterwards). Weighted random pick.
4. **Flavour customs**: `n = clamp(4 + round(2·Display + U(−1,1)), 4, 8)`, same weighting.
5. **Coherence pass** (§2.4), **distinctiveness check** (§2.5), **reasons** recorded per trait.
6. **Style** (§5), then requests to `language.md` (name, language) and `religion.md` (faith).

### 2.4 Coherence rules ("without making it stupid")
1. **Hard feasibility**: environment and lifestyle gates (no ship raids inland, no mounted archery without horse
   country, no cremation without wood, no rock tombs on alluvial plains, no fermented milk without herds).
2. **Hard rules** between customs (full list in the data table): sister's-son inheritance and mother's-brother
   residence need mother's-line descent; written code needs scribal tradition; lineage-held land excludes
   eldest/youngest-takes-all; new-household residence needs nuclear or stem households; feud needs `Honour` ≥ 0.2;
   a "no iron in rites" taboo excludes a metalwork speciality.
3. **Axis contradiction**: a custom whose affinity vector points strongly against the culture (`dot < −0.5`) is
   barred — an egalitarian people (`Hierarchy` < −0.5) never has sacred kingship or mounds for the great.
4. **Tension score**: synergy pairs +1, tension pairs −1 (e.g., "strangers vouched for" with `Openness` > 0.4,
   "chosen by lot" with hereditary castes). Below −2 the most tense custom is re-rolled (max 3 tries).
5. **One quirk allowed**: a culture may keep **one** low-probability (≥ 10% of the slot's best weight) but legal
   custom, flagged `Quirk` with a reason ("the founders' way"). One oddity makes a people memorable; two make it
   random.
6. **Every trait has a reason** (`Founder`, `Environment`, `Parent`, `Event`, `Contact`, `Quirk`, `Faith`,
   `Revival`), shown on the culture card.

### 2.5 Anti-repetition (never "desert faction A again")
Distance between cultures:
`D = AxisRMS + CoreDiff/14 + 0.3·[primary theme differs] + 0.15·[secondary differs]`
(`AxisRMS` = √mean((a−b)²) over the 16 axes). A new culture is compared with the 8 nearest living cultures by
hearth and the 8 most similar living cultures in the same biome class anywhere:
- **unrelated**: `D ≥ 1.0`; **parent or sibling** (a daughter people, §3.4): `D ≥ 0.55` **and** (≥ 3 core
  slots differ **or** the primary theme differs).
- **branch** (a regional sub-culture of the same people, §3.4a — owner, Dec 2026): `0.20 ≤ D < 0.55`, same
  primary theme, and (≥ 1 core slot **or** ≥ 2 flavour customs differ). Branches are *meant* to be close: one
  people with regional ways, like several duchy-peoples sharing one parent stock, not strangers.
- On failure, re-roll in this order until it passes (max 6 steps): secondary theme → the two most
  weakly-constrained core slots → primary theme (not for siblings) → flavour customs.

With the `rarity` factor in §2.3 this makes the fifth desert culture actively avoid the customs and themes of the
first four, while siblings stay recognisably related. The anti-repetition push applies to **unrelated** cultures
and **daughter** peoples only; branches of one people are checked only for the light branch rule above.

### 2.6 History leaves marks
Systems report events to `CultureSystem.OnEvent(settlement, kind, severity 0..1)`. Each event (a) nudges the
settlement's `Dev` at once, (b) adds `severity × population` to its culture's memory counter, (c) creates a
legend if severity ≥ 0.8. Memory then raises the weight of matching customs at the decadal step (§3.7).

| Event (source) | `Dev` nudge × severity | Customs/themes it opens |
|---|---|---|
| Famine: N < 0.7 for ≥ 3 months (`population.md`) | `Collective` +0.04, `Tightness` +0.03, `Display` −0.03, `Piety` +0.02 | seed grain sacred, full-store honour, communal granary feast, lean-month fast, taboo on the famine food |
| Epidemic (`population.md`) | `Tightness` +0.04, `Openness` −0.04, `Piety` +0.03 | cremation, water purity, strangers vouched for |
| Drought harvest (< 50% of normal, `CropModel` `Drought`) | `Collective` +0.03, `Piety` +0.02 | rain festival, water law, `Wells`/`Rain` |
| Flood (waterlogged floodplain; weather events later) | `Piety` +0.02 | flood rite, water burial, `River`; houses on mounds or stilts |
| Hard winter / herd die-off (`resources.md` herd loss ≥ 30%) | `Collective` +0.03, `Mobility` −0.02 | hoarding, `Hearth`/`Ice` |
| Raided (`founding.md` §8.4) | `Martial` +0.04, `Openness` −0.04, `Tightness` +0.02, `Hierarchy` +0.02 | hill refuges, age-set warriors, `Wall` |
| Raid or war won | `Martial` +0.03, `Honour` +0.02, `Display` +0.02 | champions, captive-taking, `Blade` |
| Conquered (politics) | `Tradition` +0.03 (reaction) | revival (§3.7) |
| Plenty: 5 good harvests in 7, stocks > 1 yr | `Display` +0.03, `Openness` +0.02 | feasting, great giving, `Feast` |
| Trade boom (market traffic, fairs) | `Commerce` +0.03, `Openness` +0.03, `Learning` +0.02 | coin and weights, fair days, guest right |
| Isolation (no foreign contact, per decade) | `Tradition` +0.01, `Openness` −0.01 | — |
| Pioneering (frontier leap, first village of a region) | `Mobility` +0.03, `Hierarchy` −0.02, `Tradition` −0.02 | founder's day |
| Nomads settle (`founding.md` §8.5) | `Mobility` −0.15 spread over 30 years | herd festival kept as heritage |

### 2.7 Year 1 seeding (replaces `founding.md` §3.4's placeholder rule)
`CultureSeeder.SeedYear1(villages, clans)`, after placement:
1. **Each dense core** gets a hidden **family root** (σ 0.40, environment of the core's mean) and is **one people
   with 2–5 regional branches** (owner, Dec 2026: sub-cultures of one parent stock, not strangers;
   `k = clamp(round(villages/50), 2, 5)`; a core's ~150–200 villages give 3–4): seeded k-means on position, seeds
   placed in the most-populated drainage basins (`basin` raster), so borders follow watersheds and ranges.
   Each branch: σ 0.10 from the root + its own local environment, same primary theme, the **branch** check
   (§2.5); they share one language (regional dialects) and one folk faith (local cults).
2. **Scattered pockets**: within 120 km of a branch's villages → join it; 120–300 km of a core → a new
   **daughter people** of that family (σ 0.20, sibling check); farther → its own family root (σ 0.40). Pockets within 150 km of each other share a
   family.
3. **Nomad clans**: clans in the same pastoral range region share a family; each clan is its own culture (σ 0.35,
   nomad priors). Hunter bands likewise.
4. **Back-story**: each culture gets 2–5 pre-Year-1 legends drawn from its land's hazards (crop risk → drought or
   famine, cold → hard winter, frontier → raids) and their imprint, so Year-1 traits already have reasons.

Expected: ~12–16 core peoples × ~3.5 branches ≈ 50, ~40–70 pocket cultures, ~12 nomad cultures → **~100–150
cultures in ~40–60 families**. Each family seeds one proto-language family (`language.md`) and one proto-faith
or folk faith (`religion.md`). A family with two or more member cultures has a hidden root record (the
proto-people, `Origin = Year1Root`) that speaks the proto-language and holds the proto-faith; a one-culture family
(a far pocket, a lone clan) has no hidden root: the culture itself is the root. So Year 1 holds ~100–150 living
cultures, languages and folk faiths, plus up to ~40–60 hidden roots, proto-languages and proto-faiths.

### 2.8 Worked examples (pure-fantasy placeholder names; real names come from `language.md`)
The world's desert is empty at Year 1 (`founding.md` §3.2), so oasis peoples arise later. That is exactly what
makes two of them different: **different origins, different histories, same kind of sand.** (`language.md` §8
generates their own names: Iruvai = *Linelre*, Doskel = *Sozonyu*, Hrunna = *Thakufu*; `religion.md` §7 follows
the first two.)

**A — the Iruvai (oasis, born by a split).** A matrilineal fishing-and-farming people on the warm southern coast
(sons away at sea for months; `Sea` theme; white-and-blue banner with a ship) sends a frontier leap in Year 131:
9 households, 240 km inland to a spring oasis (~11 foot-days with the desert terrain factor → `Reach` 0.11). The
oasis pulls `Collective`, `Hierarchy`, `Tightness` up and `Display` down; two drought famines (Years 162, 171)
become the legend *"the Two Dry Years"*. In Year 352 the six oasis villages (900 people) pass the split test
(RMS 0.24 after 221 years apart). At the split three core slots re-roll under the new axes and memory: tenure →
*water turns drawn by lot*; law → *shaming and exile*; burial → *sealed rock tombs*. `Sea` is infeasible inland,
so the primary theme re-rolls to **`Wells`** (arid ×3, drought memory ×2); secondary **`Ancestors`**. Kept from the
parent: **mother's line**, wife's-kin residence — water shares now pass from mother to daughter.

**B — the Doskel (oasis, a settled camel tribe).** A Year-1 camel clan of 600 in the desert core. Founder roll:
`Commerce` +0.45 (salt caravans), `Honour` +0.55, `Mobility` +0.8, `Gender` −0.1. Themes: **`Salt`** + **`Oath`**
(`Wells` was in the draw, but the clan's salt flats and the founders' high `Commerce` and `Honour` weight `Salt`
and `Oath` more). Herding gives
father's line ×2, but the roll lands on **both lines**; bride-wealth in camels; marry outside the clan; joint tent
households; **equal inheritance among all children** (herds split → frequent clan fission); **sacred guest right**;
oath-helpers; ambush and caravan guards; **laid in the salt** (their quirk). A dry decade and a salt market make
the clan settle in Year 233 at a well on the salt road, 500 km from the Iruvai. A trade boom follows.

**C — the Hrunna (steppe horse lords).** A Year-1 clan of 1,400 in the cold northern grassland. Founder roll:
`Martial` +0.6, `Hierarchy` +0.45, `Honour` +0.5, `Mobility` +0.9, `Wildness` +0.4, `Learning` −0.6. Themes:
**`Horse`** + **`Storm`**. Legend: *"the White Death"* (a deep-snow winter killed half the herds). Customs: father's
line, husband's-kin residence, several wives for the wealthy, bride-wealth in horses, **youngest son keeps the
hearth**, lineage pastures, **acclaimed by the riders**, feud and blood-price, **mounted archery** and raiding,
lifelong guest-friendship, **given to the sky**, first horse tamed. Quirk: **horses are never eaten** (the theme's
sacred animal; kumis is fine).

| | Iruvai (A) | Doskel (B) | Hrunna (C) |
|---|---|---|---|
| Strongest values | `Collective` +0.62, `Tightness` +0.48, `Piety` +0.35, `Display` −0.30 | `Commerce` +0.58, `Honour` +0.50, `Openness` +0.35, `Mobility` +0.40 (falling) | `Mobility` +0.85, `Martial` +0.62, `Honour` +0.55, `Learning` −0.60 |
| In a few words | rooted, devout well-keepers who share water by lot and trace descent through mothers | oath-bound salt traders who feed and shelter any stranger | proud riders who raid, avenge and give their dead to the sky |
| Core slots differing from A | — | 11 of 14 | 13 of 14 |
| Distance D to A | — | ≈ 1.6 | ≈ 2.1 |
| Houses | ochre mud brick, flat roofs, inward courtyards, compact around the wells; stepped well-shrine | salt-plastered low houses with long hide awnings (tent memory), one street along the road with a market yard | black hide ridge-tents in a ring round the chief's tent |
| Banner | parent's white and blue, now a **well** charge, wavy border (difference mark) | black swallow-tailed pennant, white **salt crystal** | streamer pole with a red disc, **horse** on black |
| Behaviour | founding ×0.8, raids ×0.5, granary and temple first | sells ×1.25, leaps ×1.6 along routes, vengeance high but raids trade partners rarely | raids ×2.4, vengeance 0.7, fission ×1.5, settling ×0.5 |
| Likely state | council of well-priests (theocracy 0.9) | league of caravan towns (city league 0.8, republic 0.7) | horse-lord rule (1.6) |

**D — sisters.** Two Year-1 sister cultures of one river core differ on 4 core slots and the secondary theme
(D ≈ 0.7): valley freeholders with a harvest festival (`Grain`) and upland lineage-land holders who fight from
ambush (`Mountain`). Same language family and faith: clearly cousins. **E — a hybrid** (§3.5): Doskel traders and
savanna farmers mixed 35–60% in a caravan town for 90 years become one people with Doskel guest right and salt
burial, the farmers' inheritance and harvest festival, and a banner split down the middle.

---

## 3. Change over time

### 3.1 Cadence
| What | When | Cost |
|---|---|---|
| `Dev` update (drift, environment, contact, minority uptake) | yearly, inside each settlement's yearly review (`settlements.md` §9.4, staggered over the months) | O(16 × ≤ 12 neighbours) |
| Events → `Dev`, memory, legends | when they happen | O(1) |
| Minority shares | yearly + when migrants arrive | O(1) |
| Culture pass: re-centre, aggregates, custom change, diffusion, splits, hybrids, extinction, effects | every 10 years per culture, staggered (culture id mod 10 → year) | O(members) |

### 3.2 Local drift (per settlement, yearly)
For each axis `a` of settlement `s` in culture `c` (G = the culture's axes):

```text
Dev[a] += σp·Np(c, province(s), year) + σr·Nr(c, region(s), year) + σl·Nl(s, year)     // drift
        + κ·Σj wj·(Dev_j[a] − Dev[a]) / Σj wj                                         // local contact
        − μ0·Reach(s)·Dev[a]                                                           // heartland pull
        + λ·(EnvPull(s)[a] − EnvPull(c)[a] − Dev[a])                                   // land pull
        + βm·share·(G_minor[a] − G[a] − Dev[a])  (if minority share ≥ 0.2)             // minority uptake
        + Σf share_f(s)·FaithPull(f)[a]   (main and minority faith of s)              // religion.md §4.1
```
- Noise is **shared at three scales** so a whole colony drifts together (fashions spread regionally): province
  (256 km cells) σp 0.018, region (64 km) σr 0.008, settlement σl 0.006, all per year, hashed from
  (worldSeed, culture, cell, year) — no storage. A big culture spread over many provinces averages out; a small
  remote one wanders. This reproduces the finding that small, isolated populations change (and lose skills)
  faster (Henrich 2004).
- **Local contact** κ = 0.3 over same-culture neighbours (`population.md`'s ≤ 12 within 3 foot-days, market town,
  parent with `KinLink` ≥ 0.3), weight `pop_j × exp(−days)`. Neighbours converge — Axelrod's local convergence that
  still leaves separate regions globally.
- **Heartland pull** μ0 = 0.02, `Reach = max(exp(−days/5), LinkReach)`, `days` = foot travel-days to the culture's
  centre (its largest Town/City, else the member nearest the population centroid; straight line × mean terrain
  cost). `LinkReach` is a hook for roads, trade routes and polities (same polity as the centre: 0.3).
- **Land pull** λ = 0.003 (half-life ~230 years).
- Stored as `short` (1/10,000 units). Read neighbours from last year's buffer, so order never matters.
- `SepYears(s)` += 1 when `Reach < 0.25`, −2 when `Reach ≥ 0.5`.

Each decade the culture is **re-centred**: `G += Σ pop·Dev / Σ pop` and every member's `Dev −= that mean`.

### 3.3 Splitting into daughter cultures (decadal)
1. **Components**: union-find over the culture's settlements, linked by the contact links above (nomad clans of the
   culture within 10 riding days). The component holding most people is the main body.
2. **Separated group** (every other component, ≥ 250 people or ≥ 2 settlements with ≥ 150) splits when
   - **Rule A (divergence)**: RMS of its mean `Dev` ≥ 0.22 **and** mean `SepYears` ≥ 150; or
   - **Rule B (long separation)**: mean `SepYears` ≥ 400 **and** RMS ≥ 0.12.
3. **Internal split** of a large main body (≥ 40 settlements and ≥ 10,000 people): seeded 2-means on `Dev`. Split
   when the two centroids are ≥ 0.30 apart (RMS), the smaller has ≥ 15% of the people and mean `SepYears` ≥ 150,
   and ≥ 75% of its members' same-culture neighbours fall in the same cluster (spatially coherent). Chains of
   villages spreading far from the heartland break into regional peoples this way unless roads, cities or a state
   hold them together.
4. **Branch or daughter?** (owner, Dec 2026). An internal split (3), or a separated group still in contact with
   the main body (its contact links carry ≥ 25 % of their normal flow, i.e. within ~10 foot-days with trade,
   marriage or pilgrimage still going on), becomes a **branch** (§3.4a): a regional sub-culture of the same
   people. Only a group that is far **and** cut off (contact below that for its whole `SepYears`) becomes a
   **daughter** people (§3.4): the strongly different outcome. A branch whose contact later falls away for
   ≥ 150 years, and whose distance from the rest of its people reaches the sibling level (`D ≥ 0.55`), is
   promoted to a daughter people (new `GroupId`), so drift still adds up over long isolation.
5. At most one split per culture per decade.

**Calibration** (throwaway Monte Carlo of the rules above, 500–800 runs per row, two notable events per century;
group = 1 province, 3 regions, 15 settlements unless noted):

| Foot-days from the heartland | Land difference (RMS) | Years to split: 10% / median / 90% |
|---|---|---|
| 5 (~150 km) | any | never (stays one people) |
| 8 (small group of 4) | 0.1 | 200 / 400 / 400 |
| 10 | 0.1 | 190 / 400 / 400 |
| 15 | 0 / 0.1 / 0.2 | 154 / 276 / 400 · 153 / 251 / 400 · 150 / 203 / 349 |
| 25 | 0.1 | 150 / 199 / 351 |
| 25, large colony (40 settlements, 2 provinces) | 0 / 0.1 | 400 / 400 / 400 · 319 / 400 / 400 |

So a group more than ~7 days' walk (~200 km on open ground, less in forest or desert) from its heartland becomes
its own people in **~150–400 years, typically 200–300** — the owner's 2–5 centuries. For comparison, Icelandic
grew apart from the other Nordic speech from the 9th-century settlement onward, with differences clearly marked
by 1050–1350 and widening after (History of Icelandic). Language divergence is `language.md`'s clock and may lag.

### 3.4a What a branch gets (regional sub-culture of the same people)
- **Axes**: parent + the group's mean `Dev` (no extra noise); members' `Dev` re-centred.
- **Core customs**: kept; each slot re-rolled with p = 0.05 (≈ 0–1 changes, usually law, food or festival slots).
- **Flavour**: each kept with 0.9; 1–2 new ones from local memory and land (a local saint-like ancestor, a
  regional dish taboo, a dance) — the visible regional colour.
- **Themes**: primary always kept; secondary kept with 0.85.
- **Check**: the **branch** rule (§2.5).
- **Style**: same architecture family and banner; palette hue shifted only 5–12°; a small difference mark.
- **Name**: `language.md` makes a regional name from the people's name plus the region's feature or founder
  ("the hill-[people]", "[founder]'s folk"); the people keeps its shared name too.
- **Language**: a regional **dialect** that stays a dialect while contact holds (`language.md` §5.3).
- **Faith**: kept; a local cult or saint-like figure at most, no sect unless `religion.md` rolls one later.
- **Ties**: branches share a `GroupId`: blending and assimilation between branches are ×2 easier, marriage
  across them is normal, and politics may later unite them (one kingdom of several regional peoples, a hook).
- **History**: `CultureEvent.Branch`.

### 3.4 What a daughter culture gets
- **Axes**: parent G + the group's mean `Dev` (+ ε σ 0.05); members' `Dev` re-centred on it.
- **Core customs**: inherited, then each slot re-rolled with probability
  `p = clamp(0.15 + 0.5·(RMS − 0.22)/0.22, 0.15, 0.5)` (≈ 2–5 changes) using the new axes, the group's
  environment and its own memory (events the group lived through, tallied from its members' event history).
- **Flavour**: each kept with 0.7; new ones from local memory and land.
- **Themes**: primary kept with 0.7 if still feasible; secondary re-rolled with 0.5.
- **Check**: sibling distinctiveness (§2.5) against the parent.
- **Style**: same architecture family adjusted to the group's land; palette hue shifted 20–40°; banner keeps the
  parent's charge if the primary theme is kept, with a **difference mark** (§5.3).
- **Name**: `language.md` is asked with the parent name, the hearth feature (river, coast, mountain), themes and
  the founder notable; typical results are place names ("the shore folk"), founder names or self-names. The
  language becomes a dialect of the parent language at once; `language.md` decides when it is a language.
- **Faith**: kept; `religion.md` may roll a local sect.
- **History**: `CultureEvent.Split` with parent, year, place and the trait changes (for the chronicle).

### 3.5 Minorities, blending and hybrids
- **Arrivals**: `population.md` migration and refugee flows carry the origin settlement's culture (split by its
  main/minor shares). `share' = (share·pop + inflowMinor)/(pop + inflow)`. A third culture larger than the current
  minority replaces it (the old minority counts as absorbed into the main culture). Towns/Cities keep up to 4.
- **Assimilation** (yearly): `share ×= (1 − a)`, with
  `a = 0.025 × (1 + 0.5·Openness_host) × (0.5 + 0.5·Similarity) × Faith × Size × Urban × Resist × Prestige`
  - `Similarity` 0..1 = 1 − D/2 (culture) blended 50/50 with `language.md` similarity;
  - `Faith` = 0.5 + 0.5·`FaithSimilarity`(host main faith, minority's main faith) (`religion.md` §8.1: 1.0 same
    faith, 0.85 sect, 0.7 same family, ~0.55 unrelated); `Size` 1.5 below 10%, 1.0 at 10–30%, 0.5 above 30% (enclaves hold);
  - `Urban` Town 1.3, City 1.6; `Resist` = 1 − 0.4·max(0, Tradition_minor) − 0.3 if the minority marries cousins
    or within rank (min 0.3); `Prestige` = clamp(P_host/P_minor, 0.5, 2).
  - Base 0.025/yr ≈ a 28-year half-life: a small minority fades in about three generations.
- **Flip**: a minority above 50% for 10 years becomes the main culture.
- **Hybrid birth** (decadal): a Town/City, or ≥ 3 linked settlements, where the same two cultures have both held
  25–75% for ≥ 60 years and neither is assimilating (|Δshare| < 5% per decade). Also: a ruling nomad elite and its
  farmer subjects after 3 generations (50%; otherwise the elite assimilates, §3.6).
- **Hybrid make-up**: axes = share-weighted mean + ε 0.08; each core slot from parent A or B (by share × prestige),
  with a 15% "third way" re-roll; one theme from each; flavour union trimmed to 8; architecture from the majority
  (it fits the land), ornament and accents from the other; banner marshalled (§5.3); language and faith requested
  as hybrids from `language.md` and `religion.md`. CK3's hybrids likewise take pillars and traditions from both
  parents.

### 3.6 Assimilation, dominance and prestige
- **Prestige** (decadal): `P = 0.2·log10(1+pop) + 0.4·log10(1+urbanPop) + 0.3·[holds a City] + 0.3·Learning
  + 0.2·[rules a polity] + 0.2·RaidWon − 0.2·Conquered` (memory terms 0..1). Copying the successful is the
  prestige bias of cultural evolution (Boyd & Richerson; Henrich).
- **Cities assimilate fastest** (`Urban` factor) and pull their hinterland: villages whose market or hub is a City
  get βh = 0.005/yr of `Dev` toward the city's `Dev` (urban fashion).
- **Conquest** (politics hook): towns of a conquered realm receive a ruling-culture minority of 5–15% (officials,
  garrison, intermarriage) growing +0.5%/yr in towns and +0.1%/yr in villages; the ruling culture's prestige ×1.5.
  Towns flip first, the countryside lags by centuries.
- **Rulers absorbed**: if the ruling culture holds < 15% of a realm's people and the subjects' prestige is
  ≥ 0.8 × the rulers', the rulers' own settlements gain a subject-culture minority at +1%/yr — a conquering elite
  dissolves into its subjects within 3–5 generations (the horse-lord cycle in `founding.md` §8.5).

### 3.7 Custom change, innovations, reaction and revival (decadal)
1. **Fit**: for each core slot, recompute all weights; if the held custom's weight < 0.25 × the best, change with
   `0.10 × (1 − 0.5·Tradition)` per decade. At most **1 core and 2 flavour changes per decade** so a people stays
   recognisable.
2. **Memory-driven**: counters above threshold (e.g., ≥ 2 severe famines in 80 years) open their customs (§2.6)
   at 15% per decade.
3. **Innovation diffusion**: for innovation `i` held by contacted cultures `d`:
   `p = 1 − exp(−r_i × Σd Contact(c,d)·√(P_d/P_c) × Fit × (1 − 0.6·max(0,Tradition)) × (1 + 0.3·Openness))`
   per decade. `Contact` = Σ over the 64 km presence grid of min(pop_c, pop_d) in the same or adjacent cells
   ÷ 1,000, plus trade flows (economy, later) and shared minorities. `r_i` 0.02–0.2. Flavour customs diffuse at
   0.3× (fashions).
4. **Invention**: `p = r0_i × √(pop/100,000) × (1 + Learning) × (1 − 0.5·Tradition)` per decade with
   prerequisites (scribal tradition needs a Town; coin needs a market ≥ 50 years and silver — the idea only; actually striking coins also needs weighed metal for ≥ 30 years and an issuer, `currency.md` §5.1).
5. **Loss**: cultures under 3,000 people with little contact lose complex customs (scribal tradition, written law,
   glass, books, masonry) at 3% per decade — Henrich's Tasmanian effect.
6. **Boundary markers**: two cultures in heavy contact that raid each other or differ strongly (D > 1.2) each have
   10% per decade to adopt a dress, food or taboo custom the other lacks. Contact sharpens identity rather than
   erasing it (Barth).
7. **Reaction and revival**: after `Conquered` memory ≥ 0.5, or ≥ 3 foreign customs adopted in 50 years, chance
   `0.2 × (0.5 + Tradition + 0.5·Honour)` per decade: `Tradition` +0.1, `Openness` −0.1 for members, one custom
   from the heritage list restored (reason `Revival`), assimilation of its people ×0.3 for 100 years.
8. **Feedback**: each held custom applies a small yearly nudge (`AxisPush`, ≤ 0.005) to members' `Dev`
   (institutions reshape values over time: a written code slowly raises `Learning`).
9. **Faith rules** (`religion.md` §2.6): while ≥ 50% of the culture's people hold faith f (`FaithId`), f's
   `CustomRules` act on step 1's weights: *favour* ×2; *ban* → weight 0, and a held banned custom changes with
   0.15 per decade; *require* → a missing required custom (if legal under the hard gates) is adopted with 0.15 per
   decade. Reason `Faith`; these changes count against the 1 core / 2 flavour cap, so a converted people changes
   its ways over generations.

### 3.8 Extinction and determinism
A culture with no main-culture settlement and < 50 people as minorities gets a `DeathYear`; it stays in the
history graph. All randomness comes from counter-based streams (`Rng.For(worldSeed, Stream.Culture…)`,
`Stream.CultureDrift`); new culture ids are assigned in sorted order (parent id, then lowest member settlement id).
Nomad clan fission keeps the culture (with ε σ 0.03); a new emergent clan (`founding.md` §8.5) is a new culture;
pastoralised villages keep theirs (`Mobility` +0.2 to `Dev`).

---

## 4. How culture drives behaviour

### 4.1 Effects (cached per culture, decadal)
All are multipliers or shifts around the neutral default (1.0 or 0), so the other documents' calibration holds
for an "average" culture. Settlements use their main culture's effects.

| Effect | Formula (axes −1..1; customs as listed) | Range | Read by |
|---|---|---|---|
| `FoundingEagerness` | 1 + 0.25·Mobility + 0.15·Property − 0.10·Tradition; eldest-takes-all +0.25, youngest +0.15, partible −0.15; wandering year +0.10 | 0.6–1.6 | `founding.md` trigger chance |
| `LeapShareMult` | (1 + 0.4·Mobility + 0.3·Commerce if coastal + ship raids 0.3) × (1 − 0.3·Tradition) | 0.5–2.0 | `founding.md` move mix |
| `FissionMult` | 1 + 0.3·Honour + 0.2·Kinship − 0.3·Collective; feud +0.4, assembly −0.2 | 0.5–2.0 | `founding.md` fission, clan splits |
| `PressureTolerance` | joint/longhouse +0.10, partible +0.08, re-allotted commons +0.05, eldest-takes-all −0.05 | −0.1…+0.15 | `founding.md` `Pland` thresholds |
| `KinBias` | 1 + 0.3·Kinship − 0.2·Openness | 0.8–1.4 | `founding.md` Kin term |
| `SettleMult` (nomads) | 1 − 0.5·Mobility + 0.3·Commerce | 0.5–2.0 | `founding.md` §8.5 |
| `MarriageAgeShiftF/M` | −1.5·Kinship; new household +1, stem +1.5, cousins −1.5, several wives −1.5 (F) / +3 (M), bride-wealth +2 (M) | −3…+3 yr | `population.md` `MarHazard` |
| `MarElasticityScale` | nuclear 1.0, stem 1.1, either-residence 0.8, kin-residence 0.7, joint 0.5, longhouse 0.4 | 0.4–1.3 | `population.md` `clim` elasticity |
| `NeverMarriedShift` | stem + eldest-takes-all +0.05; several wives (men) +0.06; shared wife (women) +0.08 | −0.03…+0.08 | `population.md` |
| `HouseholdsPerCouple` | household custom (1.0 … 0.5) | 0.5–1.0 | `population.md` `Households` formula → `HouseholdsWantingLand` |
| `FertilityMult` | several wives −0.02 (nomads' lower fertility is `population.md`'s `LifestyleFert`, not repeated here; a long-nursing custom is a later hook) | 0.95–1.0 | `population.md` `MarFert` |
| `WeddingMonth`, `FestivalMonths` (`FestivalCalendar`: per month work days lost, feast food, fast flag) | festival customs | months | `religion.md` §4.2 merged calendar → `population.md` seasonality, labour and food |
| `MigrationPropensity` | 1 + 0.3·Mobility + 0.15·Openness − 0.15·Kinship; wandering year +0.15 | 0.6–1.6 | `population.md` `Push` |
| `RefugeeWelcome` | 1 + 0.4·Openness; vouched-for 0.6, guest right 1.2 | 0.3–1.5 | `population.md` crisis flows (other-culture destinations) |
| `HerdBias` | 1 + 0.3·Mobility; livestock bride-wealth +0.15, fermented milk +0.1; the reader adds +0.2 for a settlement with `founding.md`'s `PastoralHeritage` flag | 0.7–1.5 | `settlements.md` pasture share, Herder households; `resources.md` herd mix |
| `ClearingMult` | 1 − 0.25·max(0,Wildness) + 0.1·max(0,−Wildness); sacred grove: +1 ha/hh protected woodland | 0.6–1.2 | `settlements.md`/`founding.md` assarting |
| `DietShift[DietGroup]`, `FoodTaboos`, `DrinkChoice` | food customs, taboos (species or resource ids) | ±10 points | `resources.md` `DietMix`, cull plan |
| `CraftBonus` | craft speciality → recipe family +15% | 1.0–1.15 | `resources.md` recipes |
| `ReserveMonths` | full-store honour +2, frugal +1·max(0,−Display), competitive feasting −1 | −1…+2 | `population.md` `SurplusAllowed` carry-over (60 days + 30 × ReserveMonths) |
| `FeastShare` | feasting customs × Display | 0–0.10 | `resources.md` monthly step: share of `SurplusAllowed` eaten in the festival month after a good harvest |
| `KinAidShare` | 0.2 × (1 + 0.5·Collective + 0.25·Kinship) | 0.1–0.35 | `founding.md` §6.5 aid |
| `SellShareMult` | 1 + 0.2·Commerce + 0.1·Openness | 0.7–1.3 | `settlements.md` `SellShare` |
| `ForeignMarketPenalty` | 0.3·max(0,−Openness); vouched-for +0.1 | 0–0.5 | market choice (economy) |
| `RaidPropensity` | exp(0.6·Martial + 0.4·Honour + 0.2·Hierarchy − 0.3·Commerce) × raiding 1.5 × captives 1.2 × guest right 0.9 | 0.3–3.0 | `founding.md` §8.4 raids |
| `Vengeance` | 0.5·max(0,Honour) + feud 0.3 | 0–1 | retaliation after being raided (follows prior conflict, Cao et al.) |
| `TributeAcceptance` | 1 + 0.3·Hierarchy − 0.3·Honour; held-from-headman +0.2 | 0.5–1.5 | tribute (`founding.md`, politics) |
| `LevyShareMult` | 1 + 0.15·Martial; age-sets +0.1 | 0.8–1.3 | `settlements.md` `LevyShare` |
| `BuildBias[]` | temple 1 + 0.5·Piety; granary 1 + 0.4·Collective (+famine memory); market 1 + 0.4·Commerce; palisade 1 + 0.4·Martial (+raid memory); guildhall (mutual-aid) ×1.5 | 0.5–2.0 | `settlements.md` build priority |
| `ClergyShareMult`, `WarriorShareMult` | 1 + 0.6·Piety (+temple land 0.3); 1 + 0.4·Martial + 0.3·Hierarchy | 0.5–2.0 | `settlements.md` occupations |
| `SanitationMod` | water-purity taboo +0.1 (in `Sanitation` units: ≈ −3% town deaths) | 0…+0.1 | `settlements.md` §5.4 `Sanitation` |
| `MaterialPref` | stone / timber / brick_tile / mud weights from style | — | `resources.md` building bills |

### 4.2 What kind of state emerges (hook for politics)
Culture does not create states; it **tilts which form a state takes** when politics (M4) says one forms, and
what its laws are. `PolityLeaning` is a score per form; politics multiplies it by the situation (conquest, a
city's wealth, a temple's land).

| Form (fantasy-neutral) | Score from the culture |
|---|---|
| `Chiefdom` (paramount headman over villages) | 1.0 base: the default first step |
| `Kingdom` (hereditary ruler with a warrior nobility) | 0.6·Hierarchy + 0.3·Kinship + 0.2·Martial; hereditary headman +0.5, eldest-takes-all +0.3, mounds +0.1, sacred kingship +0.4 |
| `Republic` (council of householders or merchants) | −0.5·Hierarchy + 0.5·Commerce − 0.3·Kinship + 0.2·Learning; elected +0.6, assembly law +0.3, coin +0.2 |
| `Theocracy` (rule by priests or a temple) | 0.8·Piety + 0.3·Tightness + 0.2·Hierarchy; omen leadership +0.6, temple land +0.3, ordeal +0.1; + 0.5·`ClergyPower` of the culture's main faith (`religion.md` §4.4) |
| `ClanConfederacy` (league of lineages with an assembly) | 0.5·Kinship − 0.3·Hierarchy + 0.3·Honour; rotation +0.5, council of elders +0.3, feud +0.2 |
| `HorseLordRule` (riding elite over farmers) | needs nomad origin or Mobility > 0.4: 0.5·Mobility + 0.4·Martial + 0.3·Hierarchy; acclaimed by riders +0.6, mounted archery +0.4 |
| `CityLeague` (league of towns) | needs ≥ 3 Towns: 0.6·Commerce + 0.3·Openness − 0.3·Hierarchy; mutual-aid guilds +0.3, fair days +0.2 |

### 4.3 Succession and law hooks
| Hook | From |
|---|---|
| **Succession** | hereditary + eldest-takes-all → eldest child; + partible → the realm **divided among heirs** (fragmentation); + youngest-keeps-hearth → youngest; mother's line → sister's son; council/elected → chosen from the ruler's kin or from all householders; acclaimed → the strongest war leader (crises; clan splits); lot → random among eligible; omen → priests choose; rotation → passes between lineages; contest → trial or duel |
| **Who may rule/hold office** | `Gender` ≥ 0.3 men only; ≤ −0.3 women preferred; between: either, by seniority |
| **Courts** | the law custom (compensation, feud, oath, ordeal, assembly, chief, written code, shaming) |
| **Unfree labour** | captive slavery, debt-bondage, hereditary castes (customs) |
| **Land law** | tenure + inheritance; "land never sold" taboo |
| **Minorities** | `Openness`; hospitality custom |
| **Punishment severity, conformity** | `Tightness` |
| **Record-keeping, tax efficiency** | `Learning`, scribal tradition, written law |
| **Legitimacy sources** | lineage (`Kinship`), piety, valour (`Martial`/`Honour`), wealth (`Commerce`), election, learning — weights from the axes |

Johnson's procedural-culture work (Ultima Ratio Regum) argues generated cultures matter only when they drive what
agents do; these hooks are how this one does.

---

## 5. Look on the map
The renderer gets a `CultureStyle` record per culture (parameters, not art). Land sets **materials and what is
physically sensible**; the culture picks **forms, layout, colour and ornament** among the sensible options.

### 5.1 Architecture
| Parameter | Options | Set by |
|---|---|---|
| `Material` | timber · stone · mud brick/rammed earth · wattle and daub · turf · reed · hide/felt | land: forest share, relief, aridity, cold-and-treeless, wetland, mobility; `MaterialPref` |
| `Roof` | flat/terrace · low gable · steep gable · hipped · conical (round house) · vault · dome · ridge tent · round tent | pitch from snow-cover days and rain (steep above ~60 snow days or ~1,200 mm; flat below ~300 mm); form by culture (e.g., `Collective` → long roofs, `Display` → domes and vaults where the material allows) |
| `Plan` | round · rectangular · courtyard compound · longhouse | `Kinship` (compounds), `Collective` (longhouses), `Mobility` (round) |
| `Layout` | compact cluster · courtyard quarter · street village · ring round a green · scattered farmsteads · radial round the shrine · terraces · on stilts or mounds | `Collective`, `Commerce`, `Property`, `Piety`, `Martial`, mountain, floodplain/flood memory |
| `Defence` | none · ditch and bank · palisade ring · hillfort · tower-houses · walled compounds | `Martial`, `Honour`+`Kinship`, raid memory |
| `Temple` | open grove · standing stones · pillared hall · stepped platform · round shrine · tower shrine · rock-cut · fire house · well-shrine | themes, `Wildness`, `Piety`, `Display` |
| `Ornament` | motif (geometric · interlace · animal · plant · sun-and-star · glyph · none) × density | themes; density from `Display` |
| `StyleInertia` | years a migrating culture keeps old forms (0–200) | `Tradition` |

### 5.2 Colours
- **Material colours** come from the land (ochre or grey mud, grey or red stone, dark timber, green turf, straw
  thatch, white lime or salt).
- **Accent colours** (2) from "pigment availability": earth reds and ochres everywhere; greens from forest dyes;
  blue and purple rare (higher prestige, coast or trade); white from lime or salt; black from soot or hides.
  Saturation rises with `Display`; theme hints (`Sea` blue-green, `Hearth` red-orange, `Salt` white).
- **Map hue** (culture layer): each family gets a hue sector; sisters and daughters sit within ±25° of it; a
  greedy graph colouring keeps neighbouring cultures ≥ 30° apart.

### 5.3 Banners
| Parameter | Options |
|---|---|
| `Shape` | rectangle · swallow-tail · pennant · tall standard · streamer pole · disc emblem · shield |
| `Division` | plain · per pale · per fess · per bend · quarterly · chevron · saltire · wavy · chequy · bordure |
| `Tinctures` | 2–3 from the palette, always one light and one dark next to each other (the heraldic rule of tincture exists for exactly this legibility) |
| `Charge` | from the primary theme (well, wave, ship, horse, salt crystal, star, tree, antler, flame, tower, key, hand, eye, spiral, serpent, bird, mountain, sheaf…) · count 1/3/scattered |
| `Difference` | daughters keep the parent's charge and change division or tincture or add a border (like heraldic cadency); hybrids are split down the middle, one half per parent (like heraldic marshalling) |

Shape leans on lifestyle (mobile peoples: pennants, poles), division count on `Display`, a border on
`Tightness`. Polity arms (later) start from the ruling culture's banner style.

### 5.4 Icons
`settlements.md`'s icon atlas gains a **silhouette class** per culture (flat-roof, pitched-roof, dome/vault,
round/conical, tent) × tier, tinted with the culture's map hue, with a small banner pip on Towns and Cities.

---

## 6. Data structures and cost

```csharp
namespace Simulation.Cultures
{
    public enum Axis : byte { Hierarchy, Kinship, Martial, Commerce, Tradition, Openness, Honour, Collective,
                              Piety, Mobility, Gender, Property, Display, Tightness, Wildness, Learning }        // 16
    public enum Slot : byte { Descent, Residence, MarriageForm, MarriagePayment, MarriageRule, Household,
                              Inheritance, Tenure, Leadership, Law, War, Hospitality, Burial, ComingOfAge,        // 14 core
                              Festival, Feasting, Food, Taboo, Craft, Dress, Social }                            // flavour
    public enum Theme : byte { Wells, River, Sea, Rain, Sun, Stars, Storm, Ice, Hearth, Mountain, Grove, Hunt,
                               Horse, Herd, Grain, Salt, Forge, Loom, Clay, Ancestors, Oath, Feast, Wall, Blade,
                               Road, Scales, Mask, Song, Word, Wings, Serpent, Bone }                            // 32
    public enum CultureOrigin : byte { Year1Root, Year1, Split, InternalSplit, Hybrid, NomadEmergence }
    public enum Reason : byte { Founder, Environment, Parent, Event, Contact, Quirk, Faith, Revival }
    public enum MemoryKind : byte { Famine, Epidemic, Flood, Drought, HardWinter, Raided, RaidWon, Conquered,
                                    Plenty, TradeBoom, Isolation, Pioneering }                                   // 12

    public sealed class CustomDef                       // ~190 rows, Data/Culture/customs.json
    {
        public ushort Id; public string Key; public Slot Slot; public float BaseWeight;
        public sbyte[] Affinity;                        // 16: weight *= exp(Σ k·v)
        public EnvGate Needs; public float[] EnvWeight; // hard gates (biome, feature, lifestyle, species) and soft weights
        public uint ThemeMask; public ushort[] Requires, Excludes, Synergies, Tensions;
        public MemoryKind Memory; public float MemoryGain;
        public byte ParamKind;                          // none, species, resource, colour, month
        public bool Innovation; public float DiffusionRate, InventRate;
        public EffectMod[] Effects; public sbyte[] AxisPush;
    }

    public struct CustomRef { public ushort Id; public byte Param; public Reason Why; public short SinceYear; }   // 6 B

    public sealed class Culture                          // ≈ 0.5 kB
    {
        public ushort Id, FamilyId, ParentId, ParentId2; public byte Parent2Share;    // README "parents"
        public ushort GroupId;                          // one people: its regional branches share it (§3.4a)
        public CultureOrigin Origin; public short BirthYear, DeathYear;               // founding.md OriginYear → BirthYear
        public float HearthX, HearthZ;                                                // founding.md OriginX/Z
        public byte People; public byte Lifestyle;                                    // population.md Lifestyle
        public sbyte[] Axes = new sbyte[16];
        public Theme Primary, Secondary;
        public CustomRef[] Core = new CustomRef[14]; public CustomRef[] Flavour = new CustomRef[8]; public byte FlavourCount;
        public ushort[] Heritage = new ushort[8];
        public ushort[] Memory = new ushort[12]; public List<int> Legends;
        public int LanguageId, FaithId, FolkFaithId;  // FaithId = faith most of its people hold (decadal); FolkFaithId = its own folk faith from birth
        public ulong NameSeed, StyleSeed, SoundSeed;
        public CultureStyle Style;
        // aggregates (decadal)
        public int Population, Settlements, CentreSettlement; public float Prestige; public EnvProfile Env;
        public CultureEffects Effects;                                                 // §4.1, ~120 B
    }

    public struct CultureStyle                           // 24 B, what the renderer reads
    {
        public byte Material, Roof, RoofPitch, Plan, Layout, Defence, Temple, OrnamentMotif, OrnamentDensity, SilhouetteClass;
        public byte BannerShape, Division, Charge, ChargeCount, DifferenceMark;
        public ushort MapHue; public uint WallRgb, RoofRgb; public uint Accent1Rgb, Accent2Rgb;  // packed
    }

    public sealed class CultureStore                      // per settlement, SoA, index = settlement id
    {
        // main culture id, minority id and share stay in SettlementCore (Culture, MinorCulture,
        // MinorCultureShare: settlements.md §9.2); this store does not copy them
        public short[] Dev;                               // [s*16 + axis], 1/10,000 units, double-buffered yearly
        public ushort[] SepYears; public byte[] MixDecades; public byte[] Reach;
        public Dictionary<int, (ushort id, byte share)[]> TownMix;      // ≤ 4, Towns/Cities only
        public List<Culture> Cultures; public List<int>[] Members;      // per-culture member lists
        public List<CultureEvent> History;                               // Born, Split, Hybrid, CustomChange, Flip, Extinct, Legend
        public PresenceGrid Regions;                                     // 64 km cells (128 × 64): ≤ 4 (culture, pop)
    }

    public struct CultureEvent { public short Year; public byte Kind; public ushort Culture, Other, Custom; public int Settlement; }  // 14 B
}
```

**Memory:** per settlement 32 + 2 + 1 + 1 = **36 B** → 7.2 MB at 200,000; the minority id and share (3 B) are
counted in `SettlementCore` (plus 32 B more for the double buffer during the yearly step, done per month-slice,
so ~0.7 MB extra). Cultures: ~0.5 kB × 3,000 =
1.5 MB. History: ~50,000 events over 1,000 years × 14 B = 0.7 MB. Presence grid: 8,192 × 24 B = 0.2 MB.
`SettlementCore.Culture` is a `ushort`: 65,535 ids, ample (expected ~1,000–2,000 cultures ever over 1,000 years).

**CPU:**
| Step | Work | Cost at 200k settlements |
|---|---|---|
| Yearly `Dev` update | 16 axes × ≤ 12 neighbours + 16 hashed normals (table-based) ≈ 400 ops | ~80 ms per game year single-threaded, parallel, run inside the yearly reviews (bunched in the weeks after harvests, `settlements.md` §9.1: peaks ~5× the average, ~1 ms per game day single-threaded) |
| Events | O(1) each | negligible |
| Decadal culture pass | re-centre (200k × 16), union-find (200k × 12), 2-means for ≤ ~50 large cultures, custom weights (~3,000 × 190 × ~20 ops ≈ 11 M), diffusion pairs (≤ 8,192 × 6) | ~30–60 ms per decade, staggered so ~5 ms per game year |
| Map layer | dominant culture per 16 km cell from the grid index | ~5 ms yearly |

At top speed (a year in ~12 s) culture costs well under 1% of a core.

---

## 7. Display hooks
- **Culture map layer** (new map mode): each 16 km cell coloured by the population-weighted dominant culture of
  settlements within 25 km (blank beyond); modes: *culture*, *family* (shade by family), *mixing* (hatching where a
  minority ≥ 25%), *divergence* (heat of `SepYears` × RMS `Dev`: where new peoples are forming), *themes*. Nomad
  ranges as dotted hatching in the clan's hue. At parchment zoom: dashed ink lines between cultures and culture
  names in spaced capitals across their lands.
- **Culture card** (inspector, from a settlement or the layer): banner, name, demonym, "daughter of the …, born
  Year 352 at …" (parents clickable); **in a few words** — 2–3 generated sentences from the strongest axes, themes
  and signature customs ("A rooted, devout people of the wells who share water by lot and trace descent through
  their mothers. Strangers must be vouched for. They lay their dead in sealed rock tombs."); **values** — the 5
  most extreme axes as words with a bar; **customs** grouped (family, land, power and law, war, life and death,
  festivals and food, crafts and dress), each with its reason on hover ("since the Two Dry Years, Year 171");
  **look** — house silhouette, palette, banner; **numbers** — people, settlements, urban share, languages,
  faiths, minorities, prestige; **history** — legends, custom changes, splits, hybrids, relatives with similarity %.
- **Settlement inspector line**: "People: Iruvai 82%, Doskel 18%".
- **Chronicle events**: `CultureBorn`, `CultureSplit`, `HybridFormed`, `CustomAdopted/Abandoned`,
  `InnovationArrived`, `Revival`, `CultureFlip` (a town changes people), `CultureExtinct`, `Legend`.

---

## 8. Interfaces

### 8.1 What this document provides
| To | Call / data |
|---|---|
| all | `Culture Get(id)`, `CultureOf(settlement)`, `MinorityOf(settlement)`, `Effects(cultureId)`, `Similarity(a, b)` (0..1 = clamp(1 − D/2, 0, 1)), `Prestige(id)`, `Contact(c, d)` (§3.7, cached decadally), `FestivalCalendar(id)` (§1.4 pool O: per month work days lost, feast food, fast flag, wedding month); events `CultureBorn`, `CultureSplit`, `HybridFormed`, `CultureFlip(settlement, from, to)`, `CultureExtinct` |
| `population.md`, `founding.md` | `OnArrival(settlement, CohortSet)` updates minority shares from a group's culture tags (§3.5); `OnEvent(settlement, kind, severity)` (§2.6) |
| `founding.md` | `CultureSeeder.SeedYear1(villages, clans)`; `OnSettlementFounded(daughter, mother)` (copies culture and `Dev` + founder jitter σ 0.02·√(10/households)); `NewClanCulture(range)`; the §4.1 effects marked `founding.md` |
| `population.md` | the §4.1 effects marked `population.md`; names for `Notable.NameSeed` via `language.md`; succession rule (§4.3) |
| `settlements.md` | `CultureStyle` (icons) and the §4.1 effects marked `settlements.md` |
| `resources.md` | the §4.1 food, craft, herd and material effects; `FoodTaboos` hold species ids (no slaughter for food) or resource ids (`fish`, `game`, `ale`…) — this answers `resources.md` open question 3: horse meat is a per-culture taboo |
| `language.md` | `LanguageRequest` (below) at every culture birth |
| `religion.md` | `FaithInputs` (below) at every culture birth and on request |
| politics (M4) | `PolityLeaning[]`, succession rule, office eligibility, law style, unfree-labour customs, legitimacy weights, `Prestige`; `OnConquest(polity, rulingCulture, settlements)` for §3.6 |
| map/UI | layer data, culture card, chronicle events |

```csharp
public struct LanguageRequest
{
    public ushort CultureId; public CultureOrigin Origin;
    public int ParentLanguage, SecondLanguage; public byte SecondShare;  // −1 = none; hybrids give two
    public ulong SoundSeed;          // stable per family, mutated per split: the "sound aesthetic" seed
    public sbyte[] Axes;             // all 16: e.g. Hierarchy → honorifics, Learning → script, Display → ornate names
    public Theme Primary, Secondary; // name motifs ("well", "horse")
    public byte EnvClass;            // desert, steppe, forest, coast, mountain, monsoon, cold, river plain: the
                                     // strongest of the hearth EnvProfile's Arid, Open+Pastoral, Forest, Coast,
                                     // Mountain, WarmWet+monsoon regime, Cold, River/Floodplain
    public ushort Descent, Leadership, ComingOfAge, NamingTaboo;  // patronymic vs matronymic vs clan names, titles, adult names, dead not named
    public int HearthFeature, FounderNotableId;
    public short YearsApart;         // splits: the group's mean SepYears (speech already drifted); 0 otherwise
}
public struct FaithInputs
{
    public ushort CultureId; public CultureOrigin Origin;
    public int ParentFaith, SecondFaith; public byte SecondShare;  // −1 = none: the parent culture's main faith(s)
    public sbyte[] Axes;                            // all 16 (religion.md §1 reads Piety, Hierarchy, Tightness, Wildness, Kinship, Honour, Collective, Learning, Display, Gender, Martial, Commerce, Openness)
    public Theme Primary, Secondary;                // sacred symbols and animals
    public ushort Burial, ComingOfAge; public ushort[] Festivals, Taboos;
    public float AfterlifeFocus;                    // 0.5 + 0.3·Piety; mounds/rock tombs +0.2, ancestor house +0.3, sky −0.1
    public float AncestorFocus;                     // 0.5·Kinship + ancestor customs
    public byte EnvClass; public ushort[] Memory; public int[] Legends;   // drought → rain powers, flood → river, epidemic → purity
    public byte Lifestyle;
}
```

### 8.2 What this document needs
| From | What |
|---|---|
| `language.md` | `LanguageId`; culture name, demonym, adjective; person-name and place-name generators keyed by culture; `LanguageSimilarity(a, b)` 0..1; dialect → language timing; optional exonyms |
| `religion.md` | `FaithResult Religion.Request(FaithInputs)` → faith id for each new culture; `FaithPull(f)` (≤ 0.005/yr per axis on adherents' `Dev`); `CustomRules(f)` (require/favour/ban, §3.7 step 9); `ClergyPower(f)` (theocracy, §4.2); `FaithSimilarity(a, b)` (assimilation); `IsUniversal(f)`; the merged monthly calendar (§1.4 pool O + faith holy days, `religion.md` §4.2) |
| `population.md` | apply the §4.1 marriage/household/fertility/migration multipliers (its §4.1, §5, §9: `HouseholdsPerCouple` and `MarElasticityScale` make joint and stem households possible); tag migration and refugee groups (`CohortSet`) with the origin's culture and faith and call `OnArrival`; `RefugeeWelcome` on crisis flows; report famine (N < 0.7 ≥ 3 months) and epidemics via `CultureSystem.OnEvent`; `ExtractGroup(…, Captives, …)` for captive-taking cultures |
| `settlements.md` | `SettlementCore.Culture`, `MinorCulture`, `MinorCultureShare`; the `CultureStore` side table (incl. `TownMix`, ≤ 4 shares, Towns/Cities); call `OnSettlementCreated/Abandoned/TierChanged`; the `Dev` update as a step of the yearly review (§9.4 there); apply the §4.1 multipliers; icon atlas silhouette classes |
| `founding.md` | call `SeedYear1` instead of §3.4's rule; call `OnSettlementFounded`, `NewClanCulture`, and report raids (both sides), frontier leaps, nomads settling, pastoralisation as events; use the §4.1 founding multipliers; its sketch `Culture` class is superseded by this one |
| `resources.md` | which species can be kept per cell (`Species.KeepIn`) and which resources exist (feasibility gates for customs, taboos, crafts); recipe families (`Recipe.CraftFamily`) for `CraftBonus`; house bills by material (`MaterialPref`); herd die-off (≥ 30%), drought harvests (< 50% of normal) and plenty as events |
| weather/world | `CropModel.LastOutcome`/yield vs normal (drought, flood events), site raster features, biome, snow-cover days, travel cost |
| politics (later) | polity membership and capital (`LinkReach`), conquest events, which culture rules |

---

## 9. Assumptions and open questions

**Assumptions (design values to tune in play):** the 16 axes and 32 themes; all pull sizes and σ values; drift
noise (0.018/0.008/0.006), κ 0.3, μ0 0.02, reach scale 5 days, λ 0.003; split rules (0.22 RMS + 150 years, or 400
years + 0.12); assimilation base 0.025/yr; at most 1 core change per decade; effects ranges in §4.1. The split
calibration comes from a throwaway Monte Carlo of a single separated group, not the full game; the internal-split
rule and hybrid rates are untested and need a test run with the real founding model. Culture is per group; one
minority per settlement (4 in towns). Humans only: other peoples later bring a `PeopleCulturePrior` (axis offsets,
custom weight multipliers, preferred themes) and drift scaled per generation, not per year
(`σ × √(25 / generation years)`), so long-lived peoples change more slowly. No magic: beliefs about monsters or
spirits are customs and faith content, not mechanics.

**Open questions for the owner:**
1. **Day-one diversity:** ~100–150 small peoples (default; realistic for scattered villages) or ~30–50 bigger ones
   (one per core and large pocket group)?
2. **Dark customs — decided (owner, Dec 2026): everything allowed.** Captive slavery, debt-bondage, blood feud,
   castes, and the darkest customs (human sacrifice in `religion.md`, head-taking, retainer burial, infant exposure)
   can all arise, with coherence rules keeping them rare and tied to their causes. A world setting can switch the
   darkest († in pool U and human sacrifice) off.
3. **Gender — decided (owner, Dec 2026):** per culture. The land tilts the odds (men-led more common where plough
   and herding dominate; women-led and mother's-line peoples in roughly 15–25 % of cultures), but founders,
   history and chance decide each people's `Gender`, so neighbours in the same land can differ.
4. **Split pace — decided (owner, Dec 2026):** keep ~150–400 years, but split **two ways** (§3.3 step 4):
   neighbouring regions still in contact become **branches** of one people (close, like regional duchy-peoples of
   one stock); only groups that move far away and lose touch become strongly different **daughter** peoples.
5. **Map:** show culture names in spaced capitals across their lands at continental zoom? Default map colour by
   culture or by family?
6. **Inspector:** values as plain words only (default), or also the slider numbers?

---

## Sources
Research was used for **mechanisms only**; no real culture, name, language or religion is a template. "Read" =
page or abstract read for this document; "listing" = found by search, summarised from the widely reported finding.

**Cultural evolution and drift**
- Stanford Encyclopedia of Philosophy, *Cultural Evolution* — prestige and conformist bias (Boyd & Richerson), Henrich & Boyd on noisy copying, the Tasmanian loss (read): https://plato.stanford.edu/archives/spr2023/entries/evolution-cultural/
- Henrich (2004), "Demography and Cultural Evolution: the Tasmanian case", *American Antiquity* — small effective populations lose complex skills (read): https://www2.psych.ubc.ca/~henrich/Website/Papers/HenrichTasmania.pdf
- Axelrod (1997), "The Dissemination of Culture", *J. Conflict Resolution* — similarity-weighted influence; local convergence, global polarization (abstract read): https://deepblue.lib.umich.edu/handle/2027.42/67489?show=full
- Neiman (1995), stylistic variation and neutral drift in Woodland ceramics, *American Antiquity* (listing): https://resolve.cambridge.org/core/journals/american-antiquity/article/stylistic-variation-in-evolutionary-perspective-inferences-from-decorative-diversity-and-interassemblage-distance-in-illinois-woodland-ceramic-assemblages/69A948F595717901C75F84D033F1A1C9
- Barth (1969), *Ethnic Groups and Boundaries* — group boundaries persist through contact (listing): https://twren.sites.luc.edu/phil389&elps423/barth.htm
- Turchin, *Historical Dynamics* ch. 5, metaethnic frontier theory (listing; the page lists the chapter's maps): https://peterturchin.com/research/cliodynamics/metaethnic-frontiers-in-europe
- History of Icelandic (Wikipedia) — Common Nordic to 1050, increasing divergence 1050–1350 and after (read): https://en.wikipedia.org/wiki/History_of_Icelandic

**Ecology, history and culture**
- Jackson, Gelfand & Ember (2020), "A global analysis of cultural tightness in non-industrial societies", *Proc. R. Soc. B* — war, pathogens, food scarcity and density predict tightness; natural hazards did not (read): https://pmc.ncbi.nlm.nih.gov/articles/PMC7423486
- Alesina, Giuliano & Nunn, "On the Origins of Gender Roles: Women and the Plough" (NBER w17098) (abstract read): https://www.nber.org/papers/w17098
- Cao, Enke, Falk, Giuliano & Nunn, "Herding, Armed Conflict, and a Culture of Honor: Global Evidence" — herding ancestry, retaliation after prior conflict (read): https://www.cemfi.es/ftp/pdf/papers/pew/Culture_of_honor.pdf
- Talhelm et al. (2014), rice vs wheat and interdependence, via NPR (read): https://www.npr.org/sections/thesalt/2014/05/08/310477497/rice-theory-why-eastern-cultures-are-more-cooperative
- Holden & Mace (2003), "Spread of cattle led to the loss of matrilineal descent in Africa" (read): https://pmc.ncbi.nlm.nih.gov/articles/PMC1691535
- Ember & Ember (1971), matrilocal residence and purely external warfare, via HRAF (read): https://hraf.yale.edu/ehc/hypotheses/1235
- Baker, Bulte & Weisdorf, "Why do cultures differ? Evidence from cross-cultural data" (draft) — bride price the commonest marriage mode; language group the strongest predictor of marriage mode (read): https://aeaweb.org/conference/2009/retrieve.php?pdfid=350
- Jordan, Gray, Greenhill & Mace (2009), "Matrilocal residence is ancestral in Austronesian societies" — cultural traits follow descent trees (listing): https://pmc.ncbi.nlm.nih.gov/articles/PMC2677244
- Fincher, Thornhill et al. (2008), "Pathogen prevalence predicts human cross-cultural variability in individualism/collectivism" (listing; page blocked): https://pubmed.ncbi.nlm.nih.gov/18302996/
- Schulz, Bahrami-Rad, Beauchamp & Henrich (2019), "The Church, intensive kinship, and global psychological variation", *Science* (listing; only title page read): https://www.hks.harvard.edu/centers/cid/publications/church-intensive-kinship-and-global-psychological-variation

**Games and procedural generation**
- PC Gamer, building a hybrid culture in Crusader Kings III (read): https://pcgamer.com/crusader-kings-3-ck3-hybrid-culture
- Paradox, CK3 Dev Diary #65 "One Culture Is Not Enough" — hybridization and divergence (read): https://admin-forum.paradoxplaza.com/forum/developer-diary/ck3-dev-diary-65-one-culture-is-not-enough.1480529/post-27639282
- Dwarf Fortress Wiki, *Ethic* — civilisation ethics and response levels driving relations and war (read): https://dwarffortresswiki.org/index.php/Ethic
- Johnson, procedurally generated cultures and religions driving NPC behaviour in Ultima Ratio Regum (AISB 2015) (read): https://www.cs.kent.ac.uk/events/2015/AISB2015/proceedings/aiAndGames/AI-games-15_submission_01--MarkJohnson-modelling.pdf
- Compton's "10,000 bowls of oatmeal" problem, perceptual differentiation vs uniqueness, as discussed in a CMU course reading (read): https://ems.andrew.cmu.edu/2021s/60210a/category/deliverables-02/02-reading/index.html

**Look**
- Rule of tincture (Wikipedia) — light/dark contrast for legibility (read): https://en.wikipedia.org/wiki/Rule_of_tincture
- Vernacular architecture and climate (University of Idaho lecture slides) (listing): https://www.webpages.uidaho.edu/arch463Bruce/FallPPTs/VernacularArchitecture.pdf

**This world:** split-timing calibration (§3.3) from a throwaway Python Monte Carlo of the §3.2–3.3 rules written
for this document (not kept in the repo); world facts from `README.md`, `founding.md`, `settlements.md`,
`population.md`, `resources.md`, `docs/DESIGN.md` and `CropModel.cs`.
