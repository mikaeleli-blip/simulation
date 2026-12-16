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
- Seasons are visible: snow cover and dormant vegetation follow the real temperature at each place and day.

## Time
- 1 hour per tick. 24 h days, 365-day year, 12 months (placeholder names). Starts Year 1 BE, first day of spring (Month 4, day 1), 06:00.
- Speeds: paused, 1 hour/s, 6 hours/s, 1 day/s, 1 week/s, 1 month/s.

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
