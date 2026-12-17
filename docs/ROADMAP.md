# Roadmap

## M1 – The world map (now)
- [x] World generator: coastlines from the drawing, relief, erosion, rivers, lakes, climate, biomes
- [x] North-African desert in the southern lobe of the great continent
- [x] HD 3D terrain renderer with LOD, water, seasons, parchment far view
- [x] Map camera, scale bar, terrain inspector, travel-time ruler, world clock
- [ ] Polish pass from first look in Unity (colours, exaggeration, haze)

## M1.5 – Weather and seasons (now)
- [x] Moving storms, rain and snow calibrated to the climate, temperature with fronts and day/night
- [x] Snowpack, soil water, evaporation, drought, grazing
- [x] Grain crops that respond to the weather (drought, frost, heat, waterlogging, harvest rain)
- [x] Clouds and cloud shadows, real snow cover, drought browning, weather layers, inspector
- [ ] First look in Unity: tune cloud look, colours and speed
- [ ] Weather events to hook into later systems: floods, blizzards, droughts that last for years

## M2 – People, settlements and cultures
Designed and reviewed (Dec 2026) in `docs/design/` — see `docs/design/review.md` for the build order and the
owner's open questions.
- [x] Design: population, resources, villages/towns/cities, founding + nomadic clans
- [x] Design: dynamic cultures, generated languages and names, faiths
- [x] Owner answers the open questions (`review.md` §3, `currency.md` §14)
- [x] Design: money and currency (`currency.md`)
- [ ] Generator: bake the 2 km site layers for founding and a few dozen desert oases (`founding.md`)
- [ ] Build: settlement store and scheduler → population core → food from the crop model → villages and daughter
      villages → Year-1 start (smallest playable slice: ~3,000 villages growing, starving, splitting, spreading)
- [ ] Build: markets and towns, herds and nomad clans, epidemics, cities
- [ ] Build: cultures (Year-1 peoples, drift/split/blend), languages and names, folk faiths
- [ ] Map: settlement icons and labels, culture / faith map layers, culture card in the inspector

## M3 – Economy
- Where resources occur (deposits, forests, fisheries), production chains, local markets and prices
- Trade between settlements along real paths and travel times; roads emerge from traffic

## M4 – Polities
- Chiefdoms, kingdoms, republics, theocracies, horse-lord powers forming out of cultures and faiths
- Taxes, manpower, armies, war with marching times and supply

## Later
- Weather events, plague, famine, migration
- Other peoples (elves, dwarves, halflings, orcs…) through the race hooks
