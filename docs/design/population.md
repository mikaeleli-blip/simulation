# Population (design)

Owner of: age/sex cohorts, births, deaths, marriage and households, food needs and hunger, labour supply,
disease, migration between existing places, nomad/forager demography, other peoples' parameters and the
notable-people hook. Uses the vocabulary and units of `README.md`. Numbers below were checked with a
throw-away Python model of exactly the update described here (section 11).

## 0. Summary in plain language

- Every settlement (village, town, nomad clan, camp) holds its people as **36 numbers**: women and men in
  18 age bands (0, 1–4, 5–9 … 75–79, 80+), plus how many women in each band are married, plus a 9-month
  "pregnancies in progress" queue. No individual people, except an optional handful of named notables.
- Once a month each settlement: people die (by age, sex, hunger, cold/heat, disease, town crowding), babies
  conceived 9 months ago are born, new pregnancies start, couples marry, everyone ages a little.
- **The brake on growth is land.** Young couples marry when they can get a holding. On empty land they marry
  at ~21 and the village grows ~1 %/yr; when the land is full they wait until ~26, more never marry, and growth
  stops. Bad harvests, disease and towns (which kill more than they breed) push it down further. That is the
  real pre-industrial pattern, and it gives the brief's pace on its own.
- A person eats on average **~2,190 kcal/day ≈ 0.66 kg grain-equivalent (GE) ≈ 242 kg GE a year**; a household
  of ~4.7 needs ~1.15 t GE a year. Below 90 % of needs people start to suffer; at 70 % it is famine; at 50 % mass death.
- A household can reap **~5.5 ha of winter grain** (sickle) or **~7.5 ha of spring grain** (scythe) in the
  20-day reaping window (labour per ha and the window are `resources.md`'s numbers). Harvest is the peak labour
  bottleneck.

### Key numbers other documents must use

| Quantity | Value |
|---|---|
| Normal-year rural life expectancy (both sexes) | ≈ 31 years (women 32.5, men 30.1; Coale-Demeny West level 6) |
| Infant mortality, normal year rural | ≈ 235 ‰ girls, 270 ‰ boys |
| Crude birth rate | 27 ‰ (crowded) – 43 ‰ (frontier) |
| Women's mean age at first marriage | 21 (frontier) – 23 (normal) – 26 (crowded) |
| Mean household size (rural) | ≈ 4.6–4.7 people |
| Natural growth, no crises | –0.5 %/yr (crowded) … +0.65 % (normal) … +1.15 % (frontier) |
| Frontier village with normal crises | ≈ 1.0 %/yr; a village of 100 reaches ≈ 260 in 100 years |
| Food need, average person | 2,190 kcal/day = 0.66 kg GE/day = 242 kg GE/yr |
| Worker-equivalents per person | 0.47 normal season, 0.55 at harvest |
| Harvest labour (owned by `resources.md` §4.2) | 8 worker-days/ha winter grain (sickle), 6 /ha spring grain (scythe) |
| Harvestable per household | ≈ 5.5 ha winter grain / ≈ 7.5 ha spring grain in the 20-day reaping window |
| Towns as sinks | natural change –0.1 %/yr at 4,000 people, –0.8 % at 16,000, –1.4 % at 64,000+ |

## 1. Cohort layout

**Bands (18 per sex):** `0`, `1–4`, `5–9`, `10–14`, … `75–79`, `80+`. This is the standard demographic layout
(life tables and fertility rates are published in it), and it isolates the two ages where mortality is extreme
(infants, toddlers). Single-year bands to age 20 would be more exact for marriage and labour thresholds but
cost ~1.8× memory and CPU for no visible gain at the scale of villages; 10-year bands would blur the
marriage/fertility ages that drive the whole model.

**Ageing:** each month a fraction 1/(12·width) of every band moves up one band (1/12 of infants, 1/48 of 1–4,
1/60 of 5-year bands; 80+ is open). This smears a baby boom over a few years, which is harmless here.

**Hazards per band** are the life table's central death rates m(x) (deaths per person-year). With this ageing
scheme they reproduce the table's life expectancy within 0.3 years (checked for levels 5–7); survival to
adulthood comes out ~4 % high, which the fertility calibration absorbs.

**Counts are floats** (fractional people). To keep tiny places lively and honest, settlements under 3,000
people draw the month's total births and total deaths from a Poisson distribution around the expected value
and rescale the per-band numbers to match (one draw each, cost O(1)). Any band below 0.05 person is zeroed.

### Per-settlement state (structure-of-arrays over all settlements)

```csharp
namespace Simulation.Population
{
    public static class Bands
    {
        public const int Count = 18;                       // 0,1-4,5-9,...,75-79,80+
        public static readonly byte[] Lower = {0,1,5,10,15,20,25,30,35,40,45,50,55,60,65,70,75,80};
        public static readonly byte[] Width = {1,4,5,5,5,5,5,5,5,5,5,5,5,5,5,5,5,0}; // 0 = open
        public const int FirstFertile = 4, LastFertile = 10; // 15-19 .. 45-49
    }

    public sealed class Demography           // one instance; index s = settlement slot
    {
        public float[] F, M, MF;             // [s*18+b] women, men, married women
        public float[] Pipe;                 // [s*12+slot] conceptions in progress (live-birth equivalents)
        public byte[] People;                // PeopleDef id (0 = human)
        public byte[] Lifestyle;             // Sedentary, PastoralNomad, ForagerBand, Camp
        // inputs accumulated daily by the food system
        public float[] EatenKgMonth, NeedKgMonth;
        // cached monthly outputs
        public float[] Nutrition;            // smoothed N_eff (0..1)
        public float[] NeedKgDay;            // [s*4+workLevel] kg GE per day
        public float[] Households, LandRatio, MarriageClimate, HouseholdsWantingLand;
        public float[] WorkersNormal, WorkersPeak;   // worker-equivalents (persons)
        public float[] ExtraMort; public byte[] ExtraMortMonths; // set by war/events
        public DiseaseState[] Disease;       // 8 bytes, section 8
        public float[] BirthsYear, DeathsYear, MigrantsInYear, MigrantsOutYear, StarvedYear;
    }
}
```

Memory: 3×18 floats (216 B) + 12-slot pipe (48 B) + ~25 scalars (~100 B) + disease (8 B) ≈ **370 B per
settlement → ≈ 74 MB for 200,000 settlements**. The pipe has 12 slots so other peoples can have longer
gestation; humans use 9.

## 2. The monthly update

Each settlement runs its demography step on its own day of the month (`day = id mod 28`) so the cost is
spread evenly; the step only reads and writes its own slot, so it runs in `Parallel.For`. Cross-settlement
work (migration, disease spread) runs once at month end in a separate phase.

```text
MonthlyStep(s, month):
  N   = Nutrition[s] = 0.5*N_prev + 0.5*min(1.2, EatenKgMonth/NeedKgMonth)   // body reserves smooth it
  T   = mean temperature of the month at the settlement's weather cell
  L   = Households / HouseholdCapacity(s)                                   // from settlements.md
  for each band b, sex x:
     mult = SeasonMult(b,x,T) * HungerMult(b,N) * UrbanMult(b,pop) * DiseaseMult(b,s)
            * ExtraMort[s] * LifestyleMult
     h    = BaseHazard[b,x] * mult + DiseaseExtraHazard(b,s)
     p    = h/12 * (1 - h/24)                         // ≈ 1-exp(-h/12), no exp() call
     dead[b,x] = count[b,x] * p
  if pop < 3000: rescale dead[] so the total = Poisson(total) (seeded stream)
  remove dead from F, M and proportionally from MF
  widowhood: MF[b] -= MF[b] * p_men[b..b+1]          // husbands ~ one band older
  maternal deaths: births_this_month * 0.010, taken from fertile female bands  (section 3.5)

  births  = Pipe[slot(month)]  (Poisson if small) * (1 - famineFetalLoss(N))
  F[0] += births*0.488 ; M[0] += births*0.512          // 105 boys per 100 girls
  conceptions = Σ_b MF[b]*MarFert[b] + Σ_b (F[b]-MF[b])*NonMarFert[b]
  Pipe[slot(month)] = conceptions/12 * FertMult(N) * ConceptionSeason(month) * LifestyleFert * UrbanFert

  clim = MarriageClimate(L) * MarriageHunger(N) * MarriageSeason(month) * MenAvailable
  MF[b] += (F[b]-MF[b]) * MarHazard[b] * clim^Elasticity[b] / 12

  age: for F, M, MF: out = arr[b]/(12*Width[b]); arr[b]-=out; arr[b+1]+=out
  disease state advance (section 8)
  derived: Households, HouseholdsWantingLand, NeedKgDay[4], WorkersNormal, WorkersPeak, stats
```

Cost: ~18 bands × 3 arrays × ~15 flops + ~40 scalar ops ≈ 1 µs per settlement → **~0.2 s of one core per
game month for 200,000 settlements**, i.e. ~7 ms per game day when staggered. At the top speed (1 month per
real second) that is ~20 % of one core, or ~3 % spread over 8 cores. The daily cost to this system is zero:
the food system reads the cached `NeedKgDay` and adds to the two accumulators.

## 3. Mortality

### 3.1 Baseline: Coale-Demeny West level 6 (normal year, rural, temperate)

The baseline is the **"normal year" in a village**: no famine, no epidemic beyond the everyday, temperate
climate. Level 6 gives e0 = 32.5 (women) / 30.1 (men); with crises, towns and plague, the long-run average falls
to ~27–30, which matches what we know of medieval peasants. (Early-modern England, which was healthier, ran
e0 ≈ 32–40; there ~26 % of children died before 15 against ~42 % here.) The table is computed from the
published West-region regressions (Coale, Demeny & Vaughan 1983, with Oeppen's 2018 correction, as coded in
the `demogR` package); per band central death rates, per 1,000 person-years:

| Band | Women | Men | | Band | Women | Men |
|---|---|---|---|---|---|---|
| 0 | 276.5 | 331.6 | | 40–44 | 18.2 | 22.9 |
| 1–4 | 45.1 | 45.1 | | 45–49 | 19.8 | 26.9 |
| 5–9 | 9.4 | 8.8 | | 50–54 | 25.9 | 34.4 |
| 10–14 | 7.3 | 6.3 | | 55–59 | 33.4 | 42.7 |
| 15–19 | 9.6 | 8.6 | | 60–64 | 49.6 | 58.9 |
| 20–24 | 12.0 | 12.3 | | 65–69 | 67.7 | 79.8 |
| 25–29 | 13.5 | 13.8 | | 70–74 | 100.0 | 111.6 |
| 30–34 | 15.3 | 16.0 | | 75–79 | 146.1 | 163.1 |
| 35–39 | 16.9 | 18.8 | | 80+ | 247.6 | 265.3 |

Infant probability of dying 1q0 = 0.234 (girls) / 0.271 (boys); survival to 15 = 0.59 / 0.57. These rates
**include endemic disease and ordinary violence and accidents**. The level is a `PeopleDef` parameter, so a
harsher or kinder world is one number.

### 3.2 Season, cold and heat (from the weather)

The weather model already gives daily mean temperature per 16 km cell; the settlement keeps the month's mean T.

```text
SeasonMult(b, x, T) = [1 + kCold[b] * max(0, 4 - T)/10 * (1 - 0.5*FuelSufficiency)
                         + kHeat[b] * max(0, T - 16)/10] / RefMean[b]
kCold: infant .25, 1-4 .15, 5-49 .05, 50-64 .15, 65+ .35
kHeat: infant .50, 1-4 .40, others .05          (summer gut infections of small children)
```

`FuelSufficiency` (0..1) comes from `resources.md` (firewood/peat stocks vs need); default 1. `RefMean[b]` is
the annual mean of the bracket in a reference temperate climate (Jan –1 °C, Jul 19 °C), computed once at load,
so the reference village still has exactly level-6 mortality and colder or hotter places get more deaths, with
the familiar late-winter and late-summer death peaks.

### 3.3 Hunger (see section 6 for how N is computed)

```text
H(N) = 1                              for N ≥ 0.95
H(N) = 1 + 8 * ((0.95 - N)/0.45)^2    for N < 0.95        (N=0.9: 1.10, 0.8: 1.89, 0.7: 3.5, 0.5: 9.0)
HungerMult(b, N) = 1 + wHunger[b] * (H(N) - 1)
wHunger: 0: 1.2, 1-4: 1.5, 5-9: 1.0, 10-14: 0.7, 15-44: 0.6, 45-49: 0.7, 50-54: 0.8, 55-59: 0.9,
         60-64: 1.0, 65-69: 1.2, 70-74: 1.3, 75+: 1.4
```

Calibration point, the Great Famine of 1315–17: two failed harvests with stores run down. Historians put
deaths at roughly 10–15 % in southern England and ~10 % in northern France, and the English population fell
~12 % between 1315 and 1325. In the test model a full village living a year at N ≈ 0.73 loses **~7 % from
hunger alone, ~10 % with the "famine fevers" that hunger triggers** (section 8), recovering over the next decade.
Famine also cuts conceptions (section 4), so births drop 9 months later, as in real famines.

### 3.4 Towns: the urban penalty

Pre-industrial towns killed more people than they bred and needed a steady stream of migrants just to stay
level (London ran a burial surplus for about a century after 1650; its infant mortality may have been 400–450 ‰
in the 1740s). The penalty grows with size. This is the design's only urban mortality rule; `settlements.md`
supplies just `Sanitation` (§5.4 there):

```text
UrbanMult(b, pop) = 1 + wUrban[b] * (min(1.75, 1 + 0.15*log2(pop/2000)) - 1)     (pop ≥ 2000)
wUrban: 0 and 1-4: 1.3, 5-9: 1.0, others 0.8
× (1 - 0.3*Sanitation)       Sanitation 0..1 from settlements.md (clean water, drains), default 0
UrbanFert = 0.92             (later marriage, many servants), applied to conceptions
```

| Town size | Mortality multiplier | e0 women/men | Natural change (stable pop.) |
|---|---|---|---|
| 2,000 | 1.00 | 32.5 / 30.3 | +0.3 %/yr |
| 4,000 | 1.15 | 29 / 27 | –0.1 % |
| 8,000 | 1.30 | 26 / 24 | –0.4 % |
| 16,000 | 1.45 | 23 / 21.5 | –0.8 % |
| 32,000 | 1.60 | 21 / 19 | –1.1 % |
| 64,000+ | 1.75 | 19 / 17.6 | –1.4 % |

Real towns show smaller deficits than this column because their migrants are young adults. A town of 16,000
needs ~130 immigrants a year to stay level. **Important for `settlements.md`:** a town's household capacity
must be limited by jobs (crafts, trade, service). If towns could absorb anyone, they would act as an unlimited
pressure valve and switch off the land brake.

### 3.5 Childbirth

`MaternalDeathsPerBirth = 0.010` (assumed; a commonly used pre-industrial order of magnitude). Each month
`births × 0.010` women die, taken from the fertile bands in proportion to their share of births. At load time the
baseline female rates for 15–49 are lowered by the average maternal part, so a normal year still matches level 6,
but maternal deaths rise and fall with the birth rate.

### 3.6 Violence and war (hook)

The baseline covers everyday violence. Wars and raids call `ApplyCasualties` (exact deaths by band and sex),
`AddMortality(mult, months)` (siege, devastation) or `ExtractGroup` with a captives profile. Armies also seed
dysentery and typhus (section 8) and destroy crops (food system). The war design will set the numbers.

## 4. Marriage and fertility

### 4.1 Marriage: how land sets the pace

Each month unmarried women in band b marry at a yearly rate `MarHazard[b] × clim^Elasticity[b]`. One pooled
rate covers first marriages and remarriage of widows (most unmarried women over 35 are widows):

| Band | 15–19 | 20–24 | 25–29 | 30–34 | 35–39 | 40–44 | 45–49 | 50–54 | 55–59 | 60+ |
|---|---|---|---|---|---|---|---|---|---|---|
| MarHazard (per yr) | 0.05 | 0.17 | 0.24 | 0.18 | 0.12 | 0.07 | 0.04 | 0.02 | 0.01 | 0.005→0 |
| Elasticity | 2.2 | 1.6 | 1.0 | 0.7 | 0.6 | 0.5 | 0.5 | 0.5 | 0.5 | 0.5 |

The elasticity makes young marriage much more sensitive to conditions than late marriage: when no holding is
free, couples wait, which is how north-west European communities actually kept their numbers in line with
land (the "European marriage pattern"). Couples formed a new household of their own at marriage, often after
years in service; about 60 % of English people aged 15–24 were in service between 1574 and 1821.

```text
clim(L) = 0.35 + 1.15 / (1 + exp((L - 0.95)/0.12))         // L = Households / HouseholdCapacity
   L: 0.5 → 1.47   0.8 → 1.24   0.95 → 0.93   1.0 → 0.81   1.1 → 0.61   1.2 → 0.48   1.4 → 0.38
MarriageHunger(N) = max(0.2, 1 - 2.5*(0.95 - N))  for N < 0.95, else 1
MenAvailable = min(1, 1.2 * unmarriedMen(20-49) / unmarriedWomen(15-44))   // after wars, male emigration
```

`HouseholdCapacity` (from `settlements.md` §4.3, where it is defined) = farm holdings the settlement's land supports + non-farm household
slots (crafts, labourers, service). For nomads it is the households its herds can feed (section 10).
`LandRatio` L is the single land-pressure number of the design: `founding.md` triggers daughter villages on it
and `settlements.md`'s land responses (§4.4) use it.

Marriage season multipliers (mean 1): Month 1: 1.1, 2: 1.1, 3: 0.4 (lean season), 4: 1.0, 5: 1.1, 6: 1.0,
7: 0.7, 8: 0.6 (harvest), 9: 1.0, 10: 1.6, 11: 1.6 (after harvest, end of service year), 12: 0.8. English
weddings peaked in October–November and avoided the harvest months; for other crop calendars `settlements.md`
can shift the harvest dip to the local harvest month.

**Culture and calendar modifiers** (added in review; from `culture.md` §4.1 and `religion.md` §4.2, all neutral
at 1.0 / 0 for an "average" culture, so the calibration below holds):
- `MarHazard[b]` is read at age − `MarriageAgeShiftF` (−3…+3 years, linear between bands) and × (1 − 4 ·
  `NeverMarriedShift`) (≈ +shift in never-married at 50 around the 6 % baseline); `Elasticity[b]` ×
  `MarElasticityScale` (joint and longhouse households marry with less regard to land).
- `MenAvailable` counts unmarried men from 20 + `MarriageAgeShiftM`, × (1 − `CelibateShare`) (celibate
  clergy, `religion.md`); cultures with *several wives for the wealthy* use `MenAvailable` = 1.
- `MarriageSeason(month)` × `MonthWeddingMult(s)` and `ConceptionSeason(month)` × `MonthConceptionMult(s)`, the
  settlement's merged culture-and-faith calendar (`religion.md` §4.2); `MarFert` × `FertilityMult`.

Historical range for the outputs: medieval English couples mostly married in their early twenties before the
Black Death (Yorkshire brides of the 14th–15th centuries were mostly 18–22); late-16th-century English women
married at ~25 and 10–20 % never married; Tuscan brides of the 15th century were ~18. The model spans 20–26.

### 4.2 Marital fertility

Live births per married woman-year (`MarFert`); the 20–49 total is 6.6, close to the English family
reconstitution reference value of 6.7, and about 60 % of the Hutterite maximum (0.550 at 20–24, falling to
0.061 at 45–49), as expected for a breastfeeding population with no birth control:

| 15–19 | 20–24 | 25–29 | 30–34 | 35–39 | 40–44 | 45–49 |
|---|---|---|---|---|---|---|
| 0.30 | 0.36 | 0.33 | 0.28 | 0.22 | 0.11 | 0.02 |

Births outside marriage (`NonMarFert`, per unmarried woman-year): 0.010, 0.012, 0.010, 0.006, 0.004, 0.002
(15–19 … 40–44), a few percent of all births.

**Birth spacing** is implicit in the rates: 0.33–0.36 a year means a birth every ~2.8–3 years in the prime ages
(English reconstitutions average ~30 months between births, mostly from breastfeeding). A child's death
shortens the next interval; an optional term adds `0.15 × infantDeaths` extra conceptions spread over the next
12 months (off by default; it matters little in aggregate).

**Pregnancy pipeline.** Conceptions (counted as eventual live births) wait 9 months in `Pipe`. This gives three
real effects for free: births fall 9 months after a famine or epidemic starts; pregnant women are known (food
need, section 6); and births have a season. Conception season (mean 1), from English baptism data (births
peaked in February–March, conceptions dipped in the harvest months August–November):

| Month | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Conceptions × | 0.98 | 0.98 | 1.02 | 1.10 | 1.12 | 1.10 | 1.05 | 0.88 | 0.90 | 0.92 | 0.95 | 1.00 |

For non-winter-grain calendars use `c(m) = 1 + 0.10·spring(m) – 0.12·harvestWork(m) – 0.05·heavyWork(m)`,
renormalised to mean 1.

**Modifiers:**

```text
FertMult(N) = max(0.3, 1 - 1.6*(0.95 - N))   for N < 0.95       (N 0.8: 0.76, 0.7: 0.60, 0.5: 0.30)
famineFetalLoss(N) = 0.3*max(0, 0.8 - N)                         (births lost at delivery in deep famine)
UrbanFert = 0.92; LifestyleFert: nomad 0.85, forager 0.75 (section 10); PeopleDef.Fecundity
```

Sex ratio at birth: 105 boys per 100 girls.

### 4.3 What this gives (normal years, no crises, level 6)

| Land ratio L | clim | Women's mean age at marriage | Never married at 50 | TFR | CBR ‰ | CDR ‰ | Growth/yr |
|---|---|---|---|---|---|---|---|
| ≤ 0.5 (frontier, max) | 1.47 | ≈ 21 | 4 % | 5.6–5.8 | 41–42 | 30 | +1.1–1.2 % |
| 0.92 | 1.0 | 22.8 | 6 % | 5.0 | 37 | 30.5 | +0.65 % |
| 1.05 | 0.7 | 24.5 | 11 % | 4.3 | 32 | 31 | +0.1 % |
| 1.2+ (crowded) | 0.5 | 26.2 | 17 % | 3.5 | 27 | 32 | –0.5 % |

(clim 1.8 would give marriage at 20 and +1.4 %/yr; it is the cap for special cases such as founding parties.)

## 5. Households and land pressure

```text
Households = HPC * Σ MF                             // HPC = culture.md HouseholdsPerCouple: 1.0 nuclear (neolocal),
                                                    // 0.85 stem, 0.6 joint, 0.5 longhouse (added in review)
           + 0.3 * Σ unmarried women 50+            // widows heading their own household
           + 0.2 * max(0, men 25+ - 0.95*Σ MF)      // single/widowed men with their own household
```
(`SuppressedCouples` below is × HPC too.)

This gives a rural mean household size of 4.6–4.7, against ~4.75 commonly cited for pre-industrial England and
the 4.5–5 people per household used to scale medieval tax lists. Servants and co-resident kin are counted inside
other households.

```text
LandRatio L = Households / HouseholdCapacity
SuppressedCouples = Σ_b (F[b]-MF[b]) * MarHazard[b] * (1 - clim^Elasticity[b]) clipped at 0   // per year
HouseholdsWantingLand = max(0, Households - HouseholdCapacity) + SuppressedCouples
```

`HouseholdsWantingLand` is the pressure that drives daughter villages (`founding.md`) and out-migration
(section 9). It rises smoothly from ~0 at L = 0.7 to ~3–5 % of households a year at L ≈ 1. It is the one
"landless households" count: `founding.md`'s "≥ 3 landless households" and `settlements.md`'s `EmigrantsReady`
both read it. When a daughter village
is founded, `ExtractGroup(FoundingParty)` takes young couples first (wife 20–29, husband 25–34) with ~1.6
children 0–9 each and ~0.3 single young men per couple; missing couples are formed on the spot by marrying
unmarried 20–29-year-olds (founders marry to leave). A party household is therefore ≈ 3.9 people: a party of
7 households is ~27 people. Party size (3–15 households) is `founding.md` §5.1's rule; a fission party uses the
`ClanSplit` profile instead.

## 6. Food needs and nutrition

### 6.1 Energy needs by age, sex and work level (kcal/day)

Adults use the FAO/WHO/UNU 2004 method: basal metabolism (Schofield equations; medieval men assumed 62 kg,
women 52 kg) × physical activity level (PAL). Children use the FAO child tables, scaled down ~5–10 % for
smaller medieval bodies. Work levels: **Rest** (deep winter, PAL 1.6), **Normal** (men 1.85, women 1.75),
**Heavy** (ploughing, sowing, haymaking: men 2.1, women 1.9), **Harvest** (men 2.4, women 2.1). FAO calls PAL
2.0–2.4 "vigorous", the class of farm labour with hand tools.

| Band | Men Rest / Normal / Heavy / Harvest | Women Rest / Normal / Heavy / Harvest |
|---|---|---|
| 0 | 150 (family food; breast milk is in the mother's extra) | 150 |
| 1–4 | 1,100 (all levels) | 1,000 |
| 5–9 | 1,600 | 1,500 |
| 10–14 | 2,100 / 2,300 / 2,450 / 2,600 | 1,850 / 2,000 / 2,150 / 2,250 |
| 15–19 | 2,550 / 2,900 / 3,250 / 3,700 | 2,000 / 2,250 / 2,500 / 2,850 |
| 20–29 | 2,600 / 3,000 / 3,400 / 3,900 | 2,000 / 2,200 / 2,400 / 2,650 |
| 30–59 | 2,550 / 2,950 / 3,350 / 3,800 | 2,050 / 2,200 / 2,400 / 2,650 |
| 60–69 | 2,000 / 2,250 / 2,550 / 2,950 | 1,700 / 1,800 / 2,000 / 2,200 |
| 70+ | 1,950 (all levels) | 1,700 |
| Pregnant (each pregnancy in `Pipe`) | | +285 |
| Breastfeeding (per surviving infant in band 0) | | +450 |

**Population averages:** Rest 1,980, Normal 2,190, Heavy 2,385, Harvest 2,630 kcal/day; over a farming year
(4 rest, 5 normal, 2 heavy, 1 harvest month) **2,190 kcal/day**. For comparison: Allen's "bare bones"
subsistence basket is 1,941 kcal for an adult man; 19th-century estimates for heavy male work are ~3,400–3,500.

**Grain-equivalent:** `kg GE = kcal / 3,300` (README). Average person: **0.66 kg GE/day, 242 kg GE/year**, close to
the classic ~250 kg grain per head per year used for pre-industrial subsistence. `resources.md` owns how each food
(bread grain after milling, ale, pottage, dairy, meat, fish) converts to kcal/GE; this document only states needs
in kcal and kg GE.

```text
NeedKgDay[s, w] = Σ_b (F[b]*kcalF[b,w] + M[b]*kcalM[b,w]) + 285*Σ Pipe + 450*infants, / 3300
                  × PeopleDef.KcalScale
```

Which work level applies today comes from the farm calendar (section 7): the food system passes the level when
it reads the need. Towns: non-farm households always use Normal; farm households follow the calendar.

### 6.2 Rationing (decided monthly, applied daily)

People ration ahead: they spread a shortage over the months to the next harvest instead of eating normally and
starving in spring.

```text
MonthlyRationPlan(s):
  daysToHarvest = days until the cell's usual harvest day (CropModel LastHarvestDay; nomads: next milk season)
  food   = FoodStockKgGE(s)              // resources.md: edible stocks, excluding the seed reserve
         + ExpectedFoodIncomeKg(s, daysToHarvest)   // milk, meat, fish, gardens, wages in kind, purchases
  cover  = food / (avgNeedKgDay * daysToHarvest)
  Ration = cover ≥ 1 ? 1 : cover
  if Ration < 0.85: food += CharityReleaseKg(s), recompute      // religion.md temple reserve (charity), review
  if Ration < 0.70: release 50% of SeedReserveKg into food, recompute      // "eating the seed corn"
  if Ration < 0.55: release all SeedReserveKg, recompute
  SurplusAllowed = max(0, food - avgNeed*(daysToHarvest + 60 + 30*ReserveMonths))   // above a 2-month carry-over
                   // (culture.md ReserveMonths −1…+2): may be sold, brewed or fed to animals
Daily (food system):  f = MonthFoodMult(s) (religion.md merged calendar: fasts < 1, feasts > 1; 1 when N < 0.85)
                      eaten = min(stock, NeedKgDay[w] * Ration * f);  EatenKgMonth += eaten; NeedKgMonth += need * f
```
Scaling the need by the same calendar factor means a fast is not counted as hunger and a feast does not raise N
above what was eaten (added in review).

The seed reserve (`SeedKgPerHa × hectares to sow next season`, set aside at harvest by `resources.md`, whose
per-crop seed rates are canonical: wheat 160, rye 150, barley and oats 200, pulses 180, millet 15, rice 80 kg/ha;
medieval wheat was sown at about 2 bushels an acre, ~125–135 kg/ha, more in Kent) is untouchable until famine. Eating it shrinks next year's sown area in proportion, which
is how real famines dragged into a second and third year (seed corn and draught animals were eaten in 1315–17).

### 6.3 What happens at each level of nutrition (N = smoothed eaten/need)

| N | Name | Mortality (hazard ×, before age weights) | Conceptions × | Marriages × | Labour × | Behaviour |
|---|---|---|---|---|---|---|
| ≥ 0.95 | Fed | 1 | 1 | 1 | 1 | surplus sold, brewed, fed to stock |
| 0.90 | Tight | 1.10 | 0.92 | 0.88 | 0.96 | no grain sold or brewed; poorest young leave |
| 0.80 | Dearth | 1.9 | 0.76 | 0.63 | 0.88 | famine foods, slaughter non-breeding stock, migration push ×2, epidemic risk ×2 |
| 0.70 | Famine | 3.5 | 0.60 | 0.38 | 0.80 | half the seed eaten, draught animals eaten, families flee, famine fever ×3 |
| 0.50 | Starvation | 9.0 | 0.30 | 0.20 | 0.64 | all seed eaten, mass flight; settlement may be abandoned (settlements.md) |

`Labour × = 1 - 0.8*max(0, 0.95 - N)`. Everything in between is interpolated by the formulas above.
Social rank is not modelled yet; the landed classes clearly suffered less in 1315–17, so a later "strata" layer
should split N by rank.

## 7. Labour

### 7.1 Worker-equivalents

One worker-equivalent (WE) is an adult man's day of field work. Women's normal-season weight is lower because
housework, childcare, dairying, brewing and spinning take much of their day, but at harvest everyone goes into
the fields: in English records women did roughly a quarter to a half of harvest work, depending on place.

| Band | Men normal / peak | Women normal / peak |
|---|---|---|
| 5–9 | 0.1 / 0.1 | 0.1 / 0.1 |
| 10–14 | 0.4 / 0.5 | 0.3 / 0.4 |
| 15–19 | 0.85 / 0.9 | 0.5 / 0.7 |
| 20–54 | 1.0 / 1.0 | 0.45 / 0.7 |
| 55–64 | 0.75 / 0.75 | 0.4 / 0.5 |
| 65–74 | 0.4 / 0.4 | 0.2 / 0.3 |
| 75+ | 0.1 / 0.1 | 0.05 / 0.05 |

```text
WorkersNormal = Σ count × weight_normal × LabourHunger(N) × (1 - sickShare)
WorkersPeak   = Σ count × weight_peak   × LabourHunger(N) × (1 - sickShare)   // sowing, hay, harvest
WorkerDaysPerDay = Workers × DayFactor × CalendarWork   // DayFactor 0.78 normal (≈285 working days/yr), 0.86 in peaks
CalendarWork = clamp((1 − MonthRestShare(s)) / (1 − 50/365), 0.85, 1.08)   // review: religion.md §4.2 merged
               // calendar; DayFactor already holds an ordinary ~50 days of rest and feasts; = 1 inside sowing
               // and reaping windows for farming peoples (harvest dispensation)
```

Per person: **0.47 WE normal, 0.55 at peaks**; per household ≈ 2.2 / 2.6. `sickShare` = 0.15 during an
epidemic, 0 otherwise. English farm workers put in about 260–300 days a year (estate and wage records), and
Walter of Henley's 13th-century treatise counts 44 working weeks after holy days.

### 7.2 The farming year (default dates; real dates come from `CropModel` events)

| Regime | Heavy work | Harvest (the bottleneck) | Rest |
|---|---|---|---|
| Winter grain (wheat/rye) | fallow ploughing Months 5–7, sowing Months 9–10, hay Month 6 | Months 7–8 (~day 200–230) | Months 12–2 (threshing goes on indoors) |
| Spring grain (barley/oats) | ploughing and sowing Months 3–5, hay Months 6–7 | Months 8–9 | Months 11–3 |
| Monsoon grain (millet/rice) | sowing/transplanting with the rains Months 5–7 | Months 9–11 | Months 12–3 |

The food system asks for the work level from the cell's crop stage: sowing window open → Heavy, ripe or
harvesting → Harvest, dormant/fallow in cold months → Rest, otherwise Normal.

### 7.3 Labour per hectare and land per household

Labour demand per hectare is `resources.md`'s (recipes, §4.2: `Farming.LabourPerHa`, `HarvestDaysPerHa`,
`ReapingWindowDays`); this table summarises it for the harvest-capacity check below.

| Task | Worker-days per ha | Note |
|---|---|---|
| Ploughing, one pass | ≈ 6 (2 people + team) | a team ploughed under an acre a day (~0.35 ha); fields got 2–3 passes |
| Harrowing and sowing | ≈ 1.5 | |
| Weeding | ≈ 2 | |
| **Harvest, winter grain (sickle)** | **≈ 8** | `resources.md`: reap and bind 6 ("five men reap and bind two acres a day") + carting 2. A slower reading (sickle cutting ~4 worker-days/acre) would give ~13 |
| **Harvest, spring grain (scythe)** | **≈ 6** | mowing about twice as fast as the sickle + raking, binding, carting |
| Threshing (winter) | ≈ 5 at 0.75 t/ha | `resources.md`: ~150 kg per flail-day (Clark's lower ~80 kg/day would double it); spread over winter, not a peak |
| Monsoon rice/millet | ≈ 25 transplanting + 15 harvest | assumption; no source checked |

**The reaping window is 20 days** per field (`resources.md` `ReapingWindowDays`); grain still standing after that
loses ~1 %/day. In three-field country the spring field ripens ~20 days after the winter field, so the two
windows follow each other. So:

```text
HarvestCapacityHa(s) = WorkersPeak × 0.86 × windowDays / harvestDaysPerHa
Household (2.6 WE):  ≈ 5.6 ha winter grain  or  ≈ 7.5 ha spring grain per window
```

Family labour therefore reaps the 6 ha of a middling holding (2 ha winter + 2 ha spring field) easily and the
8–10 ha of a full farmer without hired help; only virgate-plus holdings (~12 ha+) and two-field land (all grain
in one window: ~11 ha arable at most) need hired harvest labour, as big holders historically did. Most actual
holdings were smaller (under ~6 ha on average before 1348). Food check: a 6 ha holding gives ≈ 2.1 t net of seed
(`resources.md` ≈ 0.35 t per arable ha) against a household need of ~1.15 t GE, which leaves room for tithe, rent,
fodder, ale and sale. Annual labour is
~130 worker-days per person, ~600 per household, well above the ~200 an arable holding needs, so **harvest and
the plough team (oxen, `resources.md`), not the year's total, limit the land a village can farm**. One team
served ~65–75 ha of arable (Walter of Henley's "ploughland" of 160–180 acres).

## 8. Epidemics

Endemic disease is already in the baseline. On top, each settlement has a small state machine per outbreak:

```csharp
public struct DiseaseState { public byte Active, MonthsLeft, Severity; public byte S0, S1, S2, S3; byte pad; }
// S* = susceptible share (0..255) for immunising diseases
```

| Disease (placeholder) | Like | Base outbreak chance / month (village of 500) | Lasts | Deaths, % of pop | Who | More likely with | Immunity |
|---|---|---|---|---|---|---|---|
| Flux | dysentery | 0.004 | 2–4 mo | 1–3 | infants ×2, old ×1.5 | heat, famine ×3, armies/sieges ×5 | none |
| Fever | typhus | 0.002 | 3–6 mo | 2–5 | adults ×1.5 | winter, famine ×4, war ×4, crowding | weak, 5 yr |
| Pox | smallpox | imported; endemic in places > ~20,000 | 4–8 mo | 2–6 (mostly under 15) | children ×4 | susceptible share > 25 % | lifelong; S refills from births |
| Ague | malaria | chronic, not outbreaks | — | — | all | warm wetland/marsh cells: ×1.15–1.3 mortality, –10 % summer labour | — |
| Pestilence | plague | rare pandemic (below) | 6–9 mo | 30–50 % first wave, 5–15 % later waves | all ages | trade links, ports; stops in cold months | none |

Mechanics: `p_outbreak = base × (pop/500)^0.3 × hungerFactor × seasonFactor × crowding × (S if immunising)`.
Deaths of an outbreak = `pop_b × attack_b × fatality_b × Severity × EpidemicCareMult(s)` (`religion.md`: ×0.9
for the share of adherents of faiths that care for the sick, else 1), spread over its months as an extra hazard;
Severity ~ lognormal(1, 0.4). With the base rates, a village sees a noticeable epidemic every ~12 years (≈ +1 %
deaths) and a bad one every ~40 years (≈ +3 %), more often when hungry.

Spread (month-end phase): an infected settlement infects each neighbour j with
`p = 1 − exp(−β_d × Flow_ij)`, where `Flow_ij` is travellers per month from the trade/migration systems and
pilgrim flows (`religion.md` §3.10), or by default `k·√(P_i P_j)·exp(−days_ij/2)`. Ports pass infection along sea lanes. The Black Death moved roughly
600 km in a fortnight by ship but at most ~2 km a day overland, and winter slowed or halted it; one hop per
month through the neighbour graph reproduces the overland speed.

**Pestilence (owner decided Dec 2026: on; a world option turns it off):** a world event with a hazard of ~1 per 400 years once long-distance trade
exists. The first wave kills 30–50 % (England lost ~46 % in 1348–49; Benedictow estimates ~60 % for Europe), then
the region enters a "plague era": recurrences every 9–15 years for 150–300 years (England had waves in 1361–62,
1369 and 1375; Norway saw over thirty waves until 1654), at 15 %, 12 %, 10 % and then ~5–8 %. In the test model this
cut a region by ~45 % within 30 years and held it near flat for the next century, close to England 1348–1450.

## 9. Migration between existing places

This document moves people; `founding.md` decides when a new place is made.

> **As built (Dec 18, 2026, cities).** The life-cycle rule below runs with these changes, made so that towns can grow
> into cities (`SettlementSim.Markets.cs` `LifeCycleMigration`):
> - Push is 1 + crowding + hunger (leaving home for service is normal), and a town with jobs waiting has no crowding push.
> - Towns are weighed apart from the 50 km neighbour list: every town is a candidate within 3 × D. Pull is
>   ×(pop/1,000)^0.75 (1 at 1,000 people, 3.4 at 5,000, 6 at 11,000+). Reach D is 2 days × √(pop/1,000), up to
>   6 days. Attract is 2 × openings/households + 0.2, since unfilled jobs mean good wages.
> - The young of a town with work waiting mostly stay: StayWeight is 0.5 + the town's own pull × attract.
> - Townsfolk move only up the hierarchy, to bigger towns or to villages with land to spare (Ravenstein's step
>   migration).
> - Elsewhere: a town no longer fissions like a big village, and sends no land-pressure founding parties while it has
>   jobs waiting (`SettlementSim.cs`). Above 2,000 people a town's local outbreaks (not the pestilence) kill
>   ×(2,000/pop)^0.3 of the usual share, since the common diseases are endemic there and are in the urban penalty
>   (`SettlementSim.Disease.cs`).

**Life-cycle migration (yearly, Month 10, after harvest, the hiring season):**

```text
Out[b,x] = count[b,x] × base[b] × Push_i
  base (per yr): 10-14 0.5%, 15-19 3%, 20-24 3%, 25-29 1.5%, 30-44 0.5%, others 0
  Push_i = (0.5 + 1.5*clamp((L_i - 0.7)/0.6, 0, 1) + hungerPush + warPush)     // 0.5 .. ~3
           × MigrationPropensity(culture_i)                                    // culture.md §4.1, 0.6–1.6 (review)
Candidates C_i = up to 12 neighbours within 3 travel-days on foot + market town + nearest City (≤ 10 days)
Attract_j = Openings_j / Households_j   (free holdings, or urban job slots, from settlements.md) + 0.2 if Town/City
Weight_j  = Attract_j × exp(-days_ij / D),  D = 1 day (villages), 2 days (towns)
Flow_ij   = Out_i × Weight_j / (Σ_k Weight_k + StayWeight)          // StayWeight = 0.5: no openings → most stay
Sex mix: to towns 55 % women (service), to villages as couples (pairs married on arrival)
```

**Crisis migration (monthly, only for settlements in crisis):** when N < 0.85, during an epidemic or under war,
`refugees = pop × r` with r = 0.5 % (N 0.85) … 3 % (N 0.5) a month, family profile (all ages), sent to
neighbours with better N or no disease, weighted by size (towns and monasteries give charity) and, for a
destination of another culture, × `RefugeeWelcome` of the destination's culture (`culture.md` §4.1, 0.3–1.5).
Refugees arriving in a town raise its crowding and its disease risk. **Persecution refugees** (`religion.md`
§3.11) use the same `ExtractGroup(Refugees)` and go to the nearest settlement within 10 days where their faith
is main, weighted the same way.

**Culture and faith travel with people (added in review).** Every `CohortSet` (from `ExtractGroup`, life-cycle
flows, crisis flows, founding parties, captives) carries its origin's main and minority culture and faith with
their shares; `AddGroup` and the month-end application of flows call `culture.md` `OnArrival` and
`religion.md`'s arrival update, which adjust the destination's minority shares (`culture.md` §3.5).

**Seasonal labour (hook):** in the harvest month, places with spare peak labour (pastoral uplands, towns) offer
`SeasonalLabourOffer = max(0, WorkersPeak − own need) × 0.5` worker-days to neighbours within 2 days that are
short. Only worker-days move (paid in grain by the food system); people stay home.

Cost: yearly O(12) per settlement with a neighbour list maintained by `settlements.md` through the grid index;
crisis moves O(12) only where needed. Flows are computed in parallel from a read-only snapshot and applied in a
second pass (deterministic order: by settlement id).

## 10. Nomad clans, forager bands and camps

A mobile group is a settlement record with a moving position, so it uses **exactly the same cohorts and
monthly step**; it reads the weather at whatever cell it is in. Clans of 100–2,000 people sit in the Poisson
small-population regime. Differences, set by `Lifestyle`:

| | Settled farmers | Pastoral nomads (herders, horse lords, camel tribes) | Forager bands |
|---|---|---|---|
| Marital fertility × | 1.0 | 0.85 | 0.75 |
| Epidemic outbreak chance × | 1.0 | 0.5 (sparse, mobile) | 0.3 |
| Urban penalty | by size | none | none |
| Cold weights kCold × | 1.0 | 1.3 (tents, winter herding) | 1.3 |
| HouseholdCapacity from | land holdings | herd: livestock units ÷ units per household | foraging range |
| "Wanting land" means | households wanting holdings | households wanting herds (drives clan fission) | band fission |
| Work calendar | crop calendar | Heavy in spring/autumn moves and calving/lambing; Rest in winter | Normal all year |
| Diet | grain-based | milk and meat from herds, plus traded/raided grain | game, fish, plants |

Evidence and reasoning: it is often argued that mobile peoples have fewer births (long breastfeeding, mobility,
workload), but the evidence is mixed. Among the !Kung, settling with more
food did not raise fertility, but it did cut child deaths. So the multipliers are modest, and owner-tunable.
Herders rarely live on herds alone: in an FAO case study a pure milk-and-meat diet needed ~13–15 cattle per
person, and the herders actually bought up to 50 % (wet season) to 70 % (dry season) of their calories as grain. That built-in **grain hunger** is the
real reason nomads trade with or raid villages. The plant share of the diet is `resources.md`'s (§4.4, §5.1, which
owns diets): steppe herders and horse lords ~25 % bought grain, desert camel tribes ~40 % grain and dates, forest
hunters ~25 % grain and gathered food (the East African 50–70 % above is the high end). If the clan cannot get it,
the shortfall is met from the herd (slaughter) or becomes hunger. The herd-unit maths belongs to `resources.md`.

`Lifestyle` is derived from the settlement record (`settlements.md` §9.2), not stored twice: `Sedentary` = any
settlement with `Mobility = Fixed` that is not a `Camp`; `PastoralNomad` = `CampKind` `NomadClan` or `Herders`;
`ForagerBand` = `HunterBand`; `Camp` = the other camp kinds (founding party, miners, loggers, fishers, military).

**When a clan settles** (`founding.md` decides): fertility multiplier ramps 0.85 → 1.0 over 15 years; epidemic
exposure goes to the settled value within 5 years; children lose their milk. Kenyan studies of herders who
settled found more child malnutrition in drought years, with settled children drinking about a third as much milk
as nomadic ones. In the model this happens automatically if the new village's food falls short (N), so the
first years of settlement are risky. A settling clan becomes a normal village with its cohorts unchanged.

**Camps** (founding parties on the move, miners, army camps) are the same record with no land. They eat carried
stores, use the Heavy work level while travelling and get the flux multiplier if crowded.

## 11. Growth calibration (checked in a test model)

The test model is the monthly update above in Python: level-6 baseline, the marriage/fertility tables, yearly
harvests (mean 1, s.d. 0.14–0.17 with mild year-to-year carry-over and a 3–3.5 % yearly chance of a failure at
45–70 %), a 25–35 % food store, food per head falling as `(1/L)^0.7` above L = 1, and the epidemic and hunger rules.

| Case | Result |
|---|---|
| Frontier (land never runs out), normal crises, 20 runs × 200 yr | **+1.02 %/yr** (range 0.81–1.12); without crises +1.17 % |
| Full village, no crises | ≈ 0, slightly negative while it settles near L ≈ 1.05–1.1 |
| Great Famine test (harvests 0.62, 0.55 on a full village) | **–7 %** from hunger alone; ~–10 % with famine fever |
| Cradle region: 5 villages of 100 on 40 sites × 60 households, daughters at L > 0.85, 400 yr | growth 0.98 % (yr 0–100), 0.96 % (100–200), 0.81 % (200–300), 0.26 % (300–400, full); **400-yr average 0.75 %** |
| Same, with a pestilence at year 200 plus recurrences | –44 % by year 300, +0.3 %/yr after; **400-yr average 0.45 %** |

For comparison, England grew ~0.58 %/yr 1086–1190, slowed to 0.16–0.21 %/yr after 1220, stalled before 1315,
lost ~12 % in the Great Famine, peaked at ~4.8 M in 1348, then fell 48 % to 1377 under plague: an average of
~0.39 %/yr from 1086 to 1348. The model shows the same shape: **~1 %/yr where land is open, slowing to ~0 as
it fills, crashes from famine and plague, and a multi-century average of 0.2–0.5 %** once frontiers close and the
sinks (towns, wars, plague eras) operate.

**Pace check against the brief.** A cradle region of a few dozen villages of ~150 people (5,000–8,000 people
within a day or two's walk) reaches the market-town threshold within 30–60 years ("first towns after a generation
or two"). A cradle region fills its good land in ~250–350 years if founding is frictionless. Whole-world
average growth then depends mostly on how fast `founding.md` lets frontiers open. If founding is easy, the world's
good land fills in ~5–6 centuries; friction (clearing forest, distance, danger) slows that. The population side
needs no special tuning for "kingdoms after 1–3 centuries".

### Worked example: a village of 100 people for 100 years

Good land for 60 holdings (≈ 280 people at L = 1), normal harvests except a dearth in year 12 (0.75), a
**two-year famine in years 37–38 (0.60, 0.55)**, poor years at 55 (0.70), 81 (0.65) and 90 (0.80), a minor
epidemic in year 23 and a **major epidemic in year 67**. No daughter villages (expected values):

| Year | 0 | 10 | 20 | 30 | 40 | 50 | 60 | 70 | 80 | 90 | 100 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| People | 100 | 111 | 124 | 138 | 149 | 168 | 188 | 203 | 224 | 244 | 260 |
| Households | 23 | 26 | 29 | 33 | 35 | 40 | 44 | 48 | 52 | 56 | 60 |
| L | 0.38 | 0.43 | 0.49 | 0.55 | 0.59 | 0.67 | 0.74 | 0.79 | 0.87 | 0.94 | 1.00 |

What happens: births exceed deaths by ~1 a year at first, ~2 a year by year 60. In year 37 the stores (a third of a
year's need) carry the first bad harvest (N stays at 1.0). The second one drops N to 0.78: deaths double (≈ 10 instead
of ≈ 4.5), marriages and conceptions fall, and the village loses ~3 % in a year, then recovers within five
years. The year-67 epidemic kills ~12 instead of ~6. From year ~80 the land is getting full: marriage climate falls
from 1.48 to ~0.8 by year 100, women marry later and growth slows. Average over the century: **0.96 %/yr**. With
daughter-founding switched on at L > 0.85, parties of ~27 leave in years 77 and 91. The mother village ends at
~190 and the pressure goes into two new hamlets, which is exactly the hand-off to `founding.md`.

## 12. Other peoples: `PeopleDef`

Humans are one instance. Every rate above is a field. Ages are stretched in two segments so the 18-band arrays
never change size: childhood bands (0–14) by `MaturityScale`, adult bands by `AdultScale`. A band's width in years
is the human width × its scale, yearly hazards are divided by the scale (same chance of surviving the band), and
fertility per year is divided by `AdultScale` × `Fecundity`.

```csharp
public sealed class PeopleDef
{
    public byte Id; public string Name;
    public float MaturityScale = 1f, AdultScale = 1f;   // e.g. halfling ~1.3 / ~2.5 (illustrative only)
    public float LifeTableLevel = 6f;                   // Coale-Demeny West level for the baseline
    public float[] BaseHazardF = new float[18], BaseHazardM = new float[18];   // derived from the level, overridable
    public float[] MarFert = new float[18], NonMarFert = new float[18];
    public float[] MarHazard = new float[18], MarElasticity = new float[18];
    public float Fecundity = 1f, SexRatioAtBirth = 1.05f, MaternalDeathsPerBirth = 0.010f;
    public byte GestationMonths = 9;                    // ≤ 12 (pipeline size)
    public float KcalScale = 1f;                        // body size
    public float[] KcalM = new float[18*4], KcalF = new float[18*4];
    public float PlantShareOfDiet = 0.8f, MeatShare = 0.1f, DairyShare = 0.1f; // preferences for resources.md
    public float[] WorkNormalM, WorkPeakM, WorkNormalF, WorkPeakF;            // 18 each
    public float ColdTolerance = 0f, HeatTolerance = 0f; // °C shift of the 4 °C / 16 °C thresholds
    public float DiseaseResistance = 1f; public float[] DiseaseSusceptibility; // per DiseaseDef
    public float UrbanPenaltyScale = 1f;
    public ulong PreferredBiomes; public float[] BiomeAffinity;               // read by founding.md
    public float MigrationPropensity = 1f, NomadTendency = 0f;
}
```

Only humans are filled in now. A settlement holds one people; mixed towns (a halfling quarter) are a later
hook: a second, sparse cohort block keyed by settlement id.

## 13. Named notables (minimal hook)

Notables are **labels on people already counted in the cohorts**, not extra people.

```csharp
public struct Notable
{
    public int Id, Settlement, SpouseId, FatherId, MotherId, DynastyId;
    public short BirthYear, DeathYear;            // DeathYear -1 = alive
    public byte BirthMonth, People, Sex, Role;    // Role: Founder, Headman, ClanChief, Lord, Priest, GuildMaster...
    public byte DeathCause;                       // Age, Hunger, Disease id, Childbirth, Violence, Unknown
    public uint NameSeed;                         // names generated from culture + seed (language.md §4.1)
    public int NameStockId; public ushort NameIndex; public int BynameId;   // language.md §4.1 (review): fixed at
                                                  // birth, so later name-stock changes never rename anyone
}
```

When generated: founder and spouse at founding (`founding.md`); a clan chief for every nomad clan; a headman when
a hamlet becomes a village and whenever the holder dies; lords, guild masters and priests when `settlements.md` or
later politics create the office. Succession: an adult son or daughter if one plausibly exists. The chance comes
from the parent's age and the fertility and survival schedules (≈ 0.6 for a 50-year-old). Otherwise a kinsman or
outsider starts a new dynasty. Heirs are created lazily, only at succession.

Each month a living notable dies with the same hazard as his or her band in that settlement, including hunger,
disease and war, on a private RNG stream, so the chronicle can say a headman died in the pestilence. Memory:
~50 B each with the name fields; only living notables stay in the dense array, and the dead go to the history log.
Succession follows the culture's rule (`culture.md` §4.3) once politics uses it.

## 14. Interfaces

### What other systems can read or call

| Call / field | Meaning | Main user |
|---|---|---|
| `Population(s)`, `Cohort(s, band, sex)`, `Married(s, band)` | head counts | all |
| `FoodNeedKgPerDay(s, WorkLevel w)` | kg GE per day incl. pregnancy/lactation | resources |
| `FoodNeedKgPerYear(s)` | planning estimate | resources, settlements |
| `RationTarget(s)` | share of need to eat today (0..1), from the monthly plan | resources |
| `ReportEaten(s, kgGE, kgNeed)` | daily accumulator call | resources |
| `Nutrition(s)` | smoothed N (0..1) | settlements, UI |
| `SeedReleaseFraction(s)` | 0, 0.5 or 1: how much of the seed reserve may be eaten | resources |
| `WorkersAvailable(s, LabourSeason)` | worker-equivalents now (normal or peak) | resources, settlements |
| `WorkerDaysPerDay(s, LabourSeason)` | × day factor | resources |
| `HarvestCapacityHa(s, daysPerHa, windowDays)` | hectares the people can harvest | resources, settlements |
| `Households(s)`, `LandRatio(s)`, `HouseholdsWantingLand(s)` | land pressure | settlements, founding |
| `MarriageClimate(s)` | 0.35..1.5 (UI: "young people marry early/late") | UI |
| `MigrantsOut(s)`, `MigrantsIn(s)`, `Refugees(s)` | last year's flows | settlements, UI |
| `SeasonalLabourOffer(s)` | spare harvest worker-days | resources |
| `MenOfFightingAge(s)` | men 17–44 (0.6 × band 15–19 + bands 20–44) | war (later) |
| `ExtractGroup(s, GroupProfile, persons) → CohortSet` | remove a founding party, migrants, captives, clan split | founding, war |
| `AddGroup(s, CohortSet)` | add arriving people | founding, migration |
| `ApplyCasualties(s, sex, bandFrom, bandTo, count)` | violent deaths | war |
| `AddMortality(s, mult, months)` | siege, devastation; pioneer hardship (×1.3 for 36 months, `founding.md` §6.3) | war, events, founding |
| `SeedOutbreak(s, diseaseId, severity)`, `DiseaseActive(s)` | epidemics | events, trade |
| `Births/DeathsYear(s)`, `DeathsByCause(s)`, `LifeExpectancyEstimate(s)` | statistics | UI, history |
| `PeopleDef Get(byte id)` | per-people parameters | all |
| `OnEvent` reports to `culture.md` (`CultureSystem.OnEvent`) | famine (N < 0.7 for ≥ 3 months), epidemic outbreaks, with severity 0..1 | culture |

`GroupProfile` values: `FoundingParty`, `YoungMigrants` (15–29, sex mix given), `Refugees` (all ages
proportional), `Captives` (women 15–29, children 5–14), `ClanSplit` (proportional by household). A `CohortSet`
also carries its origin's culture and faith tags (main, minority, shares; §9).

### What population reads

| From | What |
|---|---|
| `WeatherModel` (16 km cell) | monthly mean of `DayTMean` (one float per cell, accumulated by weather) |
| `CropModel` (cell) | `Regime`, `Stage` (work level), `LastHarvestDay` (days to harvest), `LastYield/NormalYield` (UI and expectations) |
| `settlements.md` | `HouseholdCapacity(s)` (farm holdings + non-farm slots, §4.3), `Openings(s)`, `Tier`, `Sanitation(s)` (§5.4), `NeighbourList(s)` (≤ 12 with foot travel-days), `MarketId`, `NearestCity(s)`, farm share of households (`HhByOcc`), `CampKind`/`Mobility` (→ `Lifestyle`, §10) |
| `resources.md` | `FoodStockKgGE(s)` (excluding seed), `SeedReserveKg(s)`, `ExpectedFoodIncomeKg(s, days)`, `FuelSufficiency(s)`, herd units (nomads) |
| `culture.md` (§4.1 effects of the main culture) | `MarriageAgeShiftF/M`, `MarElasticityScale`, `NeverMarriedShift`, `HouseholdsPerCouple`, `FertilityMult`, `MigrationPropensity`, `RefugeeWelcome`, `ReserveMonths`; `OnArrival` |
| `religion.md` | merged monthly calendar (`MonthRestShare`, `MonthFoodMult`, `MonthWeddingMult`, `MonthConceptionMult`), `CharityReleaseKg(s)`, `EpidemicCareMult(s)`, `CelibateShare(s)`, pilgrim flows, persecution refugees |
| `Travel.cs` | travel-days for neighbour lists (precomputed by settlements) |
| trade (M3, later) | traveller flows between settlements (disease spread, migration weights) |

## 15. Determinism and performance notes

- RNG: one counter-based stream per (world seed, settlement id, year, month, purpose), e.g. SplitMix64 of the
  tuple, so parallel order never changes results.
- Poisson draws: Knuth's method below a mean of 30, normal approximation above. At most 2 draws per settlement per month.
- No `exp()` in the inner loop: the monthly death probability uses `h/12·(1 − h/24)`, with the multiplier
  folded into h first.
- The month-end cross-settlement phase (migration, disease spread, crisis flight) is O(settlements × 12) at most.
- Totals and UI numbers are rounded for display only; the state stays float.

## 16. Assumptions and open questions

**Assumptions**
1. West level 6 is the "normal year" for a temperate rural village; crises, towns and climate bring averages
   down to ~27–30. The level is one parameter.
2. Fractional cohorts with Poisson noise below 3,000 people are honest enough; individual people only as notables.
3. One pooled marriage rate for never-married and widowed women; no tracking of who is a widow.
4. Maternal mortality 10 per 1,000 births; reaping window 20 days (`resources.md`); rice/millet labour figures are guesses.
5. No social strata yet: famine hits the settlement's average person.
6. Seasonality tables (marriage, conception) are calibrated on English records (research only); each
   settlement's culture and faith reshape them through the merged calendar of `religion.md` §4.2 (§4.1 above).
7. Town penalty is driven by population size (a proxy for density); `Sanitation` can soften it.

**Open questions for the owner**
1. **Plague-like pandemic — decided (owner, Dec 2026): on** once long-distance trade exists (~once per 400 years,
   30–50 % deaths, then 150–300 years of recurring waves), with a world option to turn it off.
2. **Pace of filling the world:** frontier villages grow ~1 %/yr, so a cradle region fills in ~3 centuries and the
   world's good land in ~5–6 if founding is easy. Is that the intended speed, or should founding add more friction?
3. **Nomads breed a bit more slowly than farmers (×0.85):** the evidence is mixed. Keep it, or treat them the same?
4. Should cities be allowed to grow past ~60–100k (their penalty caps at ×1.75), or should the jobs cap in
   `settlements.md` stop them earlier?

## Sources

- Coale, Demeny & Vaughan (1983), *Regional Model Life Tables and Stable Populations*, via the `demogR`
  West-table code with Oeppen's correction: [demogR cdmltw](https://search.r-project.org/CRAN/refmans/demogR/html/cdmltw.html)
- Broadberry, Campbell & van Leeuwen (2011), *English Medieval Population*: [Warwick PDF](https://warwick.ac.uk/fac/soc/economics/seminars/seminars/conferences/venice3/programme/english_medieval_population.pdf)
- Great Famine of 1315–1317: [Wikipedia](https://en.wikipedia.org/wiki/Great_Famine_of_1315%E2%80%931317)
- Benedictow, "The Black Death: The Greatest Catastrophe Ever": [History Today](https://www.historytoday.com/archive/black-death-greatest-catastrophe-ever)
- Cinnirella, Klemp & Weisdorf, "Malthus in the Bedroom" (English birth spacing): [PDF](https://web.econ.ku.dk/klemp/doc/Malthus_in_the_Bedroom-Cinnirella_Klemp_Weisdorf.pdf)
- Alter, Newton & Oeppen (2020), "Re-introducing the Cambridge Group Family Reconstitutions": [PMC](https://pmc.ncbi.nlm.nih.gov/articles/PMC10923557)
- LSE Economic History WP 276 (childlessness, child mortality to 15 in reconstitutions): [PDF](https://www.lse.ac.uk/asset-library/information/wp276.pdf)
- Hutterite marital fertility standard (Coale indices): [metricgate](https://metricgate.com/calculator/hutterite-coale-fertility-indices)
- Western European marriage pattern: [Wikipedia](https://en.wikipedia.org/wiki/Western_European_marriage_pattern)
- Reid, seasonality of births and marriages in England: [CamPop blog](https://www.campop.geog.cam.ac.uk/blog/2024/12/26/seasonality/)
- Schürer, life-cycle service and leaving home: [CamPop blog](https://www.campop.geog.cam.ac.uk/blog/2025/03/20/still-living-with-mum-and-dad/)
- Laslett, "Mean household size in England since the sixteenth century": [Cambridge](https://cambridge.org/core/books/household-and-family-in-past-times/mean-household-size-in-england-since-the-sixteenth-century/087B5B4A92FAA855B1E94037DD5C2978)
- Woods, "Cities, Demographic History of": [Encyclopedia.com](https://www.encyclopedia.com/social-sciences/encyclopedias-almanacs-transcripts-and-maps/cities-demographic-history)
- Davenport, urban mortality in London and Manchester 1750–1820: [PDF](https://research.ncl.ac.uk/pauperlives/documents/DavenportCambridgeanniversarypaper16September2014.pdf)
- FAO/WHO/UNU (2004), *Human energy requirements*, children: [FAO ch. 4](https://www.fao.org/3/y5686e/y5686e06.htm); adults: [FAO ch. 5](https://www.fao.org/3/y5686e/y5686e07.htm)
- Humphries (2011), critique of the high-wage economy (Allen's bare-bones basket; work-level kcal): [PDF](https://www.nuffield.ox.ac.uk/economics/history/Paper91/humphries91.pdf)
- *Walter of Henley's Husbandry* (c. 1270s; seed, ploughing, working weeks): [Carlin](https://sites.uwm.edu/carlin/?p=306)
- Clark, *The Industrious Revolution?* lecture notes (days worked per year, threshing rates): [UC Davis](https://faculty.econ.ucdavis.edu/faculty/gclark/ecn110a/readings/chapter12)
- "Cutting the corn" (sickle vs scythe worker-days per acre): [Eclectic Light](https://eclecticlight.co/2024/09/05/the-real-country-3-cutting-the-corn/)
- Hailwood et al., harvesters in early modern England (women's share of harvest work): [Many-Headed Monster](https://manyheadedmonster.com/2025/10/16/the-experience-of-work-in-early-modern-england-iv-harvesters/)
- Claridge, peasant holdings and horses (holding sizes): [LSE PDF](https://www.lse.ac.uk/Economic-History/Assets/Documents/Seminars/EH/Papers2016-17/Claridge.pdf)
- Pennington (1992), "Did food increase fertility? !Kung and Herero": [Human Biology](https://digitalcommons.wayne.edu/humbiol/vol64/iss4/2)
- Nathan, Fratkin & Roth (1996), "Sedentism and child health among Rendille pastoralists": [RePEc](https://ideas.repec.org/a/eee/socmed/v43y1996i4p503-515.html)
- FAO, pastoral production systems (livestock per person, purchased grain share): [FAO](https://www.fao.org/4/x5547e/x5547e26.htm)
