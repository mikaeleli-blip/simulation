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
- [x] 2 km site layers for founding (computed at start-up in `SiteMap`, ~1 s) — desert oases still to come
- [x] Build: settlement store and scheduler → population core → food from the crop model → villages and daughter
      villages → Year-1 start (first slice, Dec 2026: ~3,000 villages growing, starving, splitting, spreading;
      100-year headless test: 224k → 532k people, 3,000 → 3,700 places, foundings speeding up as land fills)
- [x] Build: markets and towns (centrality, jobs, grain bought from the hinterland, Village → Town, migration;
      headless: 18 markets in Year 1, first town Year 50, 6 towns by Year 80)
- [x] Build: nomad clans first cut (herders, horse lords, camel tribes, hunter bands; seasonal moves on the real
      pasture and snow, herd condition, grain trade and raids, splitting, settling down, new clans)
- [x] Build: epidemics and the pestilence; cities — central places (regional towns and capitals), town migration
      fields, grain reach, first city ~Year 300 (Dec 2026, build status at the top of `settlements.md`)
- [ ] Build: village livestock as herds
- [x] Build: cultures (Year-1 peoples, drift/split, minorities), languages and names, folk faiths — first build Dec 2026
      (build status at the top of `culture.md`, `language.md`, `religion.md`); hybrids, prophets and spread still to come
- [x] Map: settlement icons and labels, live from the simulation; inspector shows people, food and land
- [ ] Map: culture / faith map layers, culture card in the inspector

## M3 – Economy
- [x] First slice (Dec 2026, `docs/design/trade.md`): resources placed on the map, access matters (tools, salt,
      warmth, building), yearly long-distance trade over paths, roads, rivers and sea lanes, roads built from traffic
- Where resources occur (deposits, forests, fisheries), production chains, local markets and prices
- Trade between settlements along real paths and travel times; roads emerge from traffic

## M4 – Polities
- [x] Research: government types, what makes them form and change (`docs/design/government.md`, Dec 2026)
- [x] Design: first build of realms (`docs/design/polities.md`, Dec 2026)
- [x] Realms, first build: chiefdoms, paramount chiefdoms, war-kings, feudal kingdoms, temple cities, communes,
  oligarchies, city leagues, clan confederacies and horse lords forming out of cultures and faiths; named rulers and
  heirs, succession crises, partitions, breakaways, vassals and tributaries (Dec 2026)
- [x] Zones of control on the map: realm colours and borders over the land each realm holds (B) (Dec 2026)
- Calibrate realms against `polities.md` §11 over 300 years
- Taxes, manpower, armies, war with marching times and supply

## Later
- Weather events, plague, famine, migration
- Other peoples (elves, dwarves, halflings, orcs…) through the race hooks
