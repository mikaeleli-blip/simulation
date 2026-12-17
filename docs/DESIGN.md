# Design

## Pillars
- **Player-free.** You watch history happen. Villages appear, grow and organise themselves; nothing is scripted.
- **Realistic economy and logistics.** Resources, population, manpower, trade, soldiers and war all have real
  costs and real travel times.
- **Hour by hour.** Time advances one hour at a time from Year 1 BE, with seasons and weather that matter.
- **Fantasy medieval only.** D&D-style setting; technology never leaves the medieval age.

## The world (milestone 1)
- Shape: the hand-drawn multi-continent map (`Tools/WorldGen/source_map.png`). Names come later.
- Size: **8,192 × 4,096 km**. Heightmap 8192 × 4096, **1 km per texel**. Unity units are kilometres.
- Latitude: 67°N at the top edge to 30°N at the bottom — cold north, warm south.
- Relief: the inked mountain glyphs become narrow, Alps-like ranges; the land between is mostly lowland and
  rolling hills (the great continent's middle reads like France → Poland, median ~180 m). Extra uplands and a
  few coastal ranges are procedural. Shaped by stream-power erosion on 8 → 4 → 2 km grids, domain-warped and
  detailed to 1 km. Highest peaks ~5.3 km; median land ~140 m.
- Climate: a mild world. ~50°N feels like France/Poland, the great continent's east (~56°N) like East Asia
  (green, wetter, monsoon rain from the east), and the far north (62–67°N) is frozen tundra and taiga.
  Westerlies north of ~37°N, trades south of ~33°N, orographic rain and rain shadows, lapse rate 6.5 °C/km.
- **The southern desert** (painted region, `regions/desert.png`): North-African climate — Tunis/Tripoli-like
  coasts (~19 °C, 300–450 mm), Saharan core (~29 °C mean, ~10 mm/yr). Sand seas sit in the basins with
  NE–SW linear dunes; gravel plains and rocky plateaus elsewhere; a wide steppe / dry-woodland belt grades
  into the forests. Rivers crossing it lose water like the Nile.
- Rivers: rain-weighted drainage (Fu–Budyko runoff), discharge in m³/s; ~2,600 reaches, ~167,000 km.
- Biomes: glacier, tundra, boreal/temperate/rain forest, grassland, steppe, Mediterranean, desert, subtropical
  forest, savanna, wetland, alpine, coast. Forests start untouched (year 1).

## Map view
- EU5-style: real 3D terrain (vertical exaggeration 4×, adjustable) that you tilt and zoom into, fading into a
  parchment map (same style as the source map) when zoomed out to continental scale.
- Settlements will show as icons and labels first.
- Seasons and weather are visible: the real snowpack, drought-browned grass, dormant vegetation in winter,
  clouds drifting with the winds and their shadows on the land, darker wet ground under the rain.
- Weather layers (O): temperature today, rain in the last 30 days vs normal, soil moisture, snow depth,
  grain in the fields (expected crop vs normal), last harvest vs normal, grazing. C toggles clouds.
- The inspector shows the weather now (temperature, rain or snow in mm/h, cloud, wind, local time, daylight),
  the last 30 days of rain, soil, snow depth, what the fields grow, how the crop looks and the last harvest.

## Time
- 1 hour per tick. 24 h days, 365-day year, 12 months (placeholder names). Starts Year 1 BE, first day of spring (Month 4, day 1), 06:00.
- Speeds: paused, 1 hour/s, 6 hours/s, 1 day/s, 1 week/s, 1 month/s.

## Weather and seasons (hour by hour)
Code: `Assets/Scripts/Core/Weather` (engine-free, shared with the generator), `Game/WeatherSystem.cs`.

- **Storms move across the map.** Mid-latitude cyclones ride a storm track (~46°N in winter, ~54°N in summer)
  west → east; trade-wind waves drift east → west in the south; monsoon depressions come in from the east in
  summer; afternoon thunderstorms pop up over warm land; scattered showers everywhere. They are raster-ised every
  6 hours on a 32 km grid.
- **Rain is calibrated to the climate.** Rain = climate's rain for the day × (storm field² ÷ its long-term mean).
  The long-term mean comes from an 8-year run of the same storm model in the generator (`weather_sbar.f32`), so
  long-run totals and the rainy season (winter rain on Mediterranean coasts, summer monsoon in the east) match the
  climate while each year is different: dry spells, wet months, droughts. Validation (6 simulated years): land
  rain 1,157 mm/yr vs climate 1,167; e.g. Poland-like plain 780 mm on ~165 wet days with 100+ snow-cover days.
- **Temperature** = climate + season + passing fronts (warm sectors before cold fronts) + a slow wobble, with a
  day/night swing (bigger inland, in dry air and under clear skies) on local solar time (110° of longitude).
- **The land (16 km cells, daily):** snow falls below ~1 °C and builds a snowpack that melts by degree-days
  (slower under forest); frozen soil sheds meltwater; evaporation follows Hargreaves (real sun angle and day length);
  soil water is a bucket sized by soil type that runoff empties when full. Grass growth and plant thirst follow.
- **Crops (real stuff).** Each farmable cell grows the grain local farmers would: winter wheat/rye (sown in autumn),
  spring barley/oats where winters are too hard, monsoon millet/rice where summer rain comes. Growing degree-days
  drive the stages (sprouting → growing → [winter dormancy] → flowering → grain fill → ripening). Losses: drought
  (worst at flowering), late frost and winterkill (snow insulates), heat at flowering, days of waterlogged fields,
  rain at harvest, and an early frost before the grain is ripe. Medieval yields: 0.6–1.0 t/ha in a normal year.
  Each harvest records its yield, its cause and how it compares with the local normal — the economy will read these.
- The model warms up for one simulated year on a background thread when the map loads, so the world starts with
  snow where it should be, moist or dry soils and crops already in the ground.

## People, settlements and cultures (designed, not yet built)
The full design is in `docs/design/` (start with its `README.md`): population, resources, villages/towns/cities,
founding and nomadic clans, dynamic cultures, generated languages and names, and faiths, reconciled by two
reviews (`docs/design/review.md`). In short: ~3,000 small villages and a dozen nomad clans on day one; people as
age/sex groups whose growth is braked by land; food from the weather's harvests; daughter villages filling the
empty land; markets → towns → cities; and every people unique — born from its land, founders, history and chance,
with its own language, faith and look, drifting, splitting and blending over the centuries.

## Travel (realistic, no roads yet)
| Mode | km/day on open flat ground |
|---|---|
| On foot | 30 |
| On horseback | 50 |
| Relay courier | 120 |
| Wagon | 22 |
| Marching army (with baggage) | 18 |
| Sailing ship | 120 |

Terrain multiplies distance: forest ×1.5–1.9, wetland ×2.5, desert ×1.35, glacier ×3.5, plus climbing
penalties and altitude. Example: crossing the big continent (~3,000 km) takes an army about half a year.
