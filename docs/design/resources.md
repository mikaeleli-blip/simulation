# Resources

Design draft v1 (Dec 2026). **This doc owns:** the resource catalogue, production recipes (farming, herding,
woodland, fishing, crafts, mining), storage and spoilage, the non-food household basket, and which foods supply
the kcal. **Other docs own:** kcal needs and labour supply (`population.md`), buildings, tiers and land
allocation (`settlements.md`), founding rules (`founding.md`), where deposits and wild resources occur (a later
map task; here only a climate/terrain hook), and real prices and trade (economy milestone).

## In short (plain language)
- **About 90 everyday resources plus 4 rare fantasy materials (6 ids).** Each one has a unit, a weight for
  transport, a food value, a spoilage rate and a reference price in pennies, taken from English prices of about
  1290–1340.
- **A farm household** (≈ 4.7 people, `population.md`) in the temperate heartland works about **6 ha of arable**. Under a three-field
  rotation, two-thirds of it is sown each year. It also has about **1 ha of hay meadow**, a share of common
  pasture and about **2 ha of woodland**. It keeps **one ox** (part of a shared plough team), a cow, about 8
  sheep, 2 pigs and some hens.
- **Harvests come from the crop model.** Seed is kept back first: about 160 kg/ha for wheat, which yields 4–5
  times its seed. The rest feeds people, animals and ale.
- **Animals eat grass** whose growth is the weather's `Pasture` index, and hay in winter. Deep snow, ice crusts
  and drought starve herds. That is how a hard winter kills nomads' flocks.
- **Grain in a good granary loses about 7% a year.** In hot, damp places or without a granary it loses much more.
  Villages usually reach the next harvest with little left over, so one bad year becomes a famine.
- **Nomad clans live mostly on milk and meat** from about 30 sheep-units per person. They trade animals, wool,
  felt and hides to villages for grain, iron and cloth.

## Key numbers other docs must align with

| Quantity | Value |
|---|---|
| Seed rate (kg/ha sown) | wheat 160, rye 150, barley 200, oats 200, pulses 180, millet 15, rice 80 |
| Return on seed, normal year | wheat/rye ≈ 4.5–5 : 1, barley ≈ 3–3.5 : 1, oats ≈ 2.4–2.9 : 1, millet ≈ 50 : 1 |
| Net grain per ha of arable (three-field, temperate forest soil, normal year, after seed) | ≈ 0.35 t ≈ 1.07 M kcal per ha per year (fallow included) |
| Land per farm household (temperate, middling) | 6 ha arable (half-virgate; small farmer 3–5, full farmer 8–10) · 1 ha meadow · 3 ha pasture/common · 2 ha woodland · 0.2 ha garden ≈ **12 ha** (→ ~40 people/km² at full use). This middling total is the unit of `settlements.md`'s `HouseholdCapacity` (L = 1); its "squeezed" (4–5 ha arable) and "comfortable" (8–10 ha) budgets bracket it |
| Animals per farm household (middling) | 1 ox, 1 cow + young, 8 sheep, 2 pigs, 6 poultry, 0.15 horse |
| Ploughing | 8-ox heavy team: 0.4 ha/day per ploughing, ~180 working days/yr → one team per ~65–75 ha arable (Walter's 160–180-acre ploughland) ≈ **1 ox per 9 ha minimum**; villages usually keep ~1 per household (carting, harrowing) |
| Labour (worker-days/ha/yr) | winter grain 30, spring grain 22, pulses 20, hay 10, millet 40, vineyard 120, rice paddy 200 |
| Harvest labour and window (read by `population.md`) | winter grain 8 wd/ha (sickle: reap and bind 6, cart 2), spring grain 6 wd/ha (scythe); reaping window 20 days per field, then 1 %/day loss |
| Fuel per household | 1.1 t + 0.8 kg per heating degree-day (base 15.5 °C) → ≈ 3.5 t/yr temperate, 6 t boreal, 2 t Mediterranean |
| Grain storage loss | 0.6 %/month in a granary at 10 °C; × (1 + 0.06·(T−10)); × 1.3 humid; × 2 without granary |
| Nomad household | ≈ 150 sheep-units (30 per person) ≈ 30 grazing units; herd supplies ~70–75 % of kcal; buys ≈ 300 kg grain/yr |
| New farming village kit (per household) | seed for ≈ 2 ha of the first crop sown (≈ 320–400 kg), food ≈ 550 kg grain-eq carried + 6–9 months drawn from the parent if within 2 days (`founding.md` §6.5), 1.5 tool sets, ¼ plough, 1 ox, 1 cow, 4 sheep, 1 pig, 4 hens, 20 kg salt |

## 1. Conventions
- **Units:** `kg` (food, bulk), `L` (drinks, milk), `head` (livestock), `piece` (goods), `m³` (timber),
  `m²` (cloth), `t` (stone). Weight per unit drives transport. A wagon carries about 1 t, a pack horse 100 kg, a
  camel 150–200 kg and a porter 25 kg; boats and ships go by tonnage.
- **Old measures used to convert sources:** bushel ≈ 35 L. Bushel weights: wheat 25 kg, rye 24, barley 21,
  oats 15, pulses 27. Quarter = 8 bushels. Acre = 0.405 ha. Yard 0.91 m, ell 1.14 m. Wool sack = 364 lb = 165 kg.
- **Value:** pennies (d), England c. 1290–1340. An unskilled labourer earned about 1–1.5 d a day around 1310
  and a master mason 4 d in 1351. Values are reference prices in a **producing region**. Import mark-ups come
  from markets later.
- **Food:** kcal per unit *as stored*, net of husk, so `FoodValueKcal(id)` can be used directly.
  Grain-equivalent kg = kcal / 3,300.
- **Loss:** fraction of stock lost per month in proper storage at 10 °C (§6). **Perishable** means it must be
  eaten or processed within the shelf life in days. **Wear** is the share used up per year by durables in use.

## 2. Catalogue

### 2.1 Grains and pulses (all kg)
| id | kcal/kg | loss %/mo | d/kg | grows in (hook) | used for |
|---|---|---|---|---|---|
| `wheat` | 3,300 | 0.6 | 0.34 | WinterGrain cells; spring wheat in SpringGrain cells (yield ×0.8) | bread, flour, seed, best ale |
| `rye` | 3,200 | 0.6 | 0.29 | WinterGrain; cold, sandy, boreal soils | black bread, pottage |
| `barley` | 3,000 | 0.6 | 0.31 | SpringGrain everywhere; autumn-sown in Mediterranean | malt/ale, pottage, feed |
| `oats` | 2,600 | 0.8 | 0.25 | SpringGrain; wet, cool, poor soils | horse feed, pottage, oat malt |
| `millet` | 3,000 | 0.3 | 0.25 | SummerGrain cells; dry steppe/savanna fields | porridge, flatbread, millet beer |
| `rice` (paddy) | 2,800 | 0.5 | 0.30 | SummerGrain cells with wet ground (floodplain, wetland, terraces) | boiled grain, rice wine |
| `pulses` | 3,300 | 0.5 | 0.20 | spring field in any regime (peas, beans, vetch, lentils, chickpeas; soybeans in the east) | pottage, horse/pig feed, restore soil |

Prices: wheat 8.6 d, barley 6.5 d and oats 3.7 d a bushel on average in 1288–1315 (Campbell/Farmer data in
Munro's lecture notes). Oxford in 1310 paid 6 s 8 d–8 s a quarter for wheat, 5 s for barley and 2 s 8 d for oats.
Rye, millet, rice and pulses are interpolated.

### 2.2 Garden, orchard, fodder
| id | unit | kcal | loss %/mo | d | hook | notes |
|---|---|---|---|---|---|---|
| `vegetables` | kg | 300 | 12 | 0.15 | any farmed cell | cabbage, leeks, onions, roots; garden ~5 t/ha |
| `fruit` | kg | 500 | 20 | 0.2 | temperate/Mediterranean orchards | also makes cider (a `wine` variant) |
| `dried_fruit` | kg | 2,700 | 1 | 1.5 | raisins and figs (Mediterranean), dates (desert oases) | England paid 1–4 d/lb for imports |
| `hay` | kg | feed 0.85 kg DM | 1.5 | 0.03 | meadow (moist grassland, floodplain) | winter feed |
| `straw` | kg | feed 0.4 kg DM | 1 | 0.01 | by-product: ≈1.2 kg per kg of grain | bedding, thatch, poor fodder, manure |

### 2.3 Livestock (head; herd rules in §4.3)
| id | live kg | d | notes |
|---|---|---|---|
| `cattle` | 250 | 100 | cows, bulls, young stock (cow 6 s in 1285–90, 9 s 5 d mid-14th c.); yak = alpine variant |
| `oxen` | 350 | 156 | draught (13 s 1¼ d mid-14th c.) |
| `horse` | 300 | 180 | work, pack, riding, steppe ponies; mules and donkeys folded in (draught horse 10–20 s, 13th c.) |
| `warhorse` | 500 | 4,800 | trained destrier or courser (£10 for a high-grade riding horse; up to £80 for a warhorse, 13th c.) |
| `sheep` | 30 | 14 | 1 s 5 d mid-14th c.; wool, milk, meat, folding manure |
| `reindeer` | 100 | 24 | tundra and taiga herds (owner, Dec 2026): milk, meat, hides, sled and pack; grazes lichen (winter `Pasture` ×0.5 penalty instead of ×0.2), ~1.5 sheep-units; value a design estimate |
| `goat` | 30 | 10 | milk, browse; Mediterranean, mountains, desert edges |
| `pig` | 60 | 30 | 2–3 s in 1338; woodland pannage, scraps |
| `poultry` | 1.5 | 1 | hens and geese (fowl 1 d, 1338); eggs folded in |
| `camel` | 450 | 240 | desert and dry steppe; milk, pack, meat (no English price; estimate) |

### 2.4 Animal products
| id | unit | kcal | loss %/mo (shelf) | d | notes |
|---|---|---|---|---|---|
| `milk` | L (1.03 kg) | 650 | perishable, 1 day | 0.15 | drunk fresh or made into cheese/butter/kumis |
| `cheese` | kg | 3,300 | 1.5 | 1.0 | hard and skim cheese, nomad dried curd |
| `butter` | kg | 7,200 | 3 (salted) | 2.0 | |
| `meat` | kg | 2,200 | perishable, 4 days (×3 below 0 °C) | 0.6 | fresh beef, mutton, pork, poultry, horse, camel |
| `salt_meat` | kg | 2,800 | 1.5 | 1.0 | salted, smoked or dried meat; bacon |
| `tallow` | kg | – | 1 | 2.5 | candles, soap, grease (not counted as food) |
| `wool` | kg | – | 0.3 | 6 | raw greasy wool, ≈0.7 kg per fleece |
| `felt` | kg | – | 0.5 | 8 | nomad tents, cloaks, saddle cloths |
| `hides` | piece (25 kg) | – | 1 | 24 | 1 = cattle/horse hide; camel 1.5; sheep/goat skin 0.1 |
| `leather` | kg | – | 0.3 | 5 | shoes, harness, saddles, armour |
| `honey` | kg | 3,000 | 0.1 | 2 | sweetener, mead; beeswax value folded in |

### 2.5 Fish and wild
| id | unit | kcal | loss %/mo (shelf) | d | hook |
|---|---|---|---|---|---|
| `fish` | kg | 900 | perishable, 2 days | 0.4 | sea, lake, river, fishponds |
| `salt_fish` | kg | 1,500 | 1 (dried 0.3) | 0.8 | salted herring in barrels; wind-dried cod on cold, dry, windy coasts |
| `game` | kg | 1,800 | perishable, 4 days | 0.8 | deer, boar, hare, wildfowl |
| `furs` | piece (0.3 kg) | – | 0.5 | 6 (squirrel ½–1, sable 12–60) | boreal/temperate forest, tundra |

### 2.6 Fuel and building
| id | unit | loss %/mo | d | notes |
|---|---|---|---|---|
| `firewood` | kg air-dry (1 m³ solid ≈ 650 kg) | 0.2 | 0.006 | any woodland; carriage is most of its price |
| `charcoal` | kg | 0.2 | 0.08 | 5 kg wood → 1 kg; smelting, smithing (1.8× wood heat) |
| `peat` | kg | 0.5 | 0.004 | wetland, boreal and tundra bogs (0.85× wood heat) |
| `coal` | kg | 0 | 0.025 | seams (deposit); 2× wood heat; 2 s per chaldron (~1 t) at Newcastle, 1377–78 |
| `timber` | m³ (700 kg green) | 0.2 | 24 | building, ships, wagons, furniture |
| `stone` | t | 0 | 18 | quarries; delivered stone cost 3 s 4 d–10 s/ton at Rochester in 1367 |
| `lime` | kg quicklime | 3 (slakes when damp) | 0.03 | from limestone or chalk; mortar, tanning, marling |
| `brick_tile` | piece (1.5 kg) | 0 | 0.05 | clay lowlands; tiles cost 2 s 6 d–5 s per thousand in the 1350s–60s |

### 2.7 Ores, minerals, metals (kg unless noted)
| id | loss | d | hook / notes |
|---|---|---|---|
| `iron_ore` | 0 | 0.01 | bog ore (wetland, boreal), ironstone |
| `copper_ore` | 0 | 0.03 | ≈3 % Cu; veins in hills and mountains |
| `tin_ore` | 0 | 3 | washed black tin, ≈65 % Sn; stream gravels below granite uplands; very rare |
| `lead_ore` | 0 | 0.2 | galena, ≈70 % Pb plus 0.03–0.1 % Ag; the main silver source |
| `gold_ore` | 0 | 0.0085 | pay gravel or vein rock, about 1 g/t by default (deposit sets grade) |
| `gems` | 0 | 60 (piece) | chance finds in gem-bearing gravels and veins |
| `salt` | 0.3 | 0.15 | brine springs, sea coasts, salt flats, rock salt (price is an estimate) |
| `iron` | 0.1 | 1.6 | wrought bar; about 7 s per hundredweight (Leeds Castle) |
| `steel` | 0.1 | 4 | edges, springs, weapons |
| `copper` / `tin` / `bronze` | 0 | 5 / 6 / 6 | bronze includes brass: bells, cauldrons, fittings |
| `lead` | 0 | 0.5 | roofs, pipes, salt pans, silver refining |
| `silver` | 0 | 720 | money metal: 240 d were struck from a Tower pound (~350 g) of sterling |
| `gold` | 0 | 8,500 | assumes gold:silver ≈ 11.5 : 1 |

### 2.8 Fibres and textiles
| id | unit | loss | d | notes |
|---|---|---|---|---|
| `flax` / `hemp` | kg fibre | 0.5 | 1.5 / 1.0 | hemp also makes rope, sacking and sailcloth |
| `linen` | m² | 0.3 | 10 | shirts, sheets, sails, padded armour |
| `wool_cloth` | m² (0.45 kg) | 0.5 | 12 | russet and blanket; peasant cloth cost 8 d–1 s 3 d a yard |
| `fine_cloth` | m² (0.6 kg) | 0.5 | 30 | dyed, fulled broadcloth (lords' cloth 2–3 s a yard, 1289–90); scarlet ×3 |
| `silk` | m² | 0.3 | 30 | value in its homeland; England paid 10–12 s a yard (15th c.) |
| `dyes` | kg | 0.5 | 3 | woad, madder, weld, kermes, alum mordant |

### 2.9 Drink and processed food
| id | unit | kcal | loss %/mo (shelf) | d | notes |
|---|---|---|---|---|---|
| `malt` | kg | 3,100 | 1.5 | 0.35 | 4 bushels of malt sold for 2 s in 1282 |
| `ale` | L | 400 | perishable, 14 days | 0.25 | 1–1.5 d a gallon; unhopped; hopped beer is a later variant |
| `wine` | L | 700 | 2; spoils after ~12 months | 1.0 | 3–4 d a gallon cheapest, 8–10 d best |
| `mead` | L | 1,000 | 0.3 | 1.5 | honey drink of the north |
| `kumis` | L | 400 | perishable, 7 days | 0.15 | fermented mare's milk (steppe) |
| `flour` | kg | 3,300 | 3 | 0.4 | from any grain |
| `bread` | kg | 2,400 | perishable, 5 days | 0.35 | town bakers; households bake their own |
| `olive_oil` | kg | 8,800 | 0.5 | 2 | Mediterranean |

### 2.10 Goods, arms, luxuries (durables wear in use)
| id | unit (kg) | wear %/yr | d | what one unit is |
|---|---|---|---|---|
| `tools` | piece (8) | 10 | 32 | household set: axe, spade, sickle, scythe, billhook, knife, hoe |
| `plough` | piece (60) | 15 | 30 | heavy plough or ard with iron share and coulter |
| `wagon` | piece (300) | 8 | 120 | 1 t payload; a two-wheeled cart = 0.4 wagon (iron-bound cart 4 s, c.1350) |
| `boat` | piece (2,000) | 7 | 1,200 | fishing or river boat, 3–6 crew |
| `ship` | piece | 4 | 24,000 | seagoing cog of ~100 t burden |
| `barrel` | piece (25; 160 L) | 15 | 8 | holds salt fish, ale, wine, flour |
| `household_goods` | piece (40) | 5 | 60 | furniture, pots, pottery, bedding, cookware |
| `arms` | piece (3) | 3 | 30 | one man's melee arms: spear or axe, sword or long knife, shield |
| `bow` | piece (1.5) | 10 | 24 | bow + 24 arrows; a crossbow counts as 2 |
| `light_armour` | piece (6) | 8 | 60 | padded jack + iron cap |
| `heavy_armour` | piece (15) | 3 | 600 | mail hauberk or munition plate + bascinet (a bascinet cost 13 s 4 d in 1369) |
| `spices` | kg | 0.5 | 30 | pepper (~1 s/lb in 1279–80), cinnamon, cloves, sugar; saffron ×10 |
| `glass` | kg | 2 | 3 | windows, vessels |
| `parchment` | piece (sheet) | 0.2 | 2 | records, charters, books |
| `books` | piece | 0.5 | 240 | 126 books were valued at £113 in 1397 |
| `jewellery` | piece | 0 | 180 | worked silver/gold with gems |

**Folded in (no separate id):** eggs → poultry · beeswax → honey · cider and perry → `wine` made from fruit ·
hopped beer → `ale` · stockfish → `salt_fish` · donkeys and mules → `horse` · yak → `cattle` · grapes and olives →
made straight into `wine` and `olive_oil` · alum → `dyes` · pottery and metalware → `household_goods` · arrows and
crossbows → `bow` · rope and sailcloth → `hemp`/`linen`. Free local inputs that are not stocked: clay, sand, bark,
dung, water.

## 3. Rare fantasy materials
These are grounded metals and woods, not magic. They are rare, deep, slow and costly. Where they turn up, they
should cause "rushes" and wars, not flood the economy.

| | **Mithril** | **Adamantine** | **Starmetal** | **Ironwood** |
|---|---|---|---|---|
| ids | `mithril_ore` → `mithril` | `adamant_ore` → `adamantine` | `sky_iron` | `ironwood` (m³) |
| What it is | light silver-white metal, tougher than steel, never tarnishes | near-black, very dense, very hard metal | meteoric nickel-iron, naturally steely | dark hardwood that sinks; resists rot, fire and worm |
| Forms where (map hook) | native-metal grains in deep quartz–silver veins in the old cores of high ranges (Alpine, > 2,000 m), always beside silver/lead deposits | nodules in slivers of mantle rock (serpentinite) along mountain-belt sutures, and in old impact craters | wherever it fell; found where it lies in plain sight (desert, steppe, tundra, glacier edges) | old-growth subtropical and temperate rainforest, wet lowlands below 800 m |
| How rare | 3–8 deposits in the world, each 50–500 kg of metal; ore ~1 kg/t | 5–10 deposits, each 0.2–2 t; ore ~5 kg/t | one find every ~20–50 years worldwide (seeded event), 10–500 kg | 2–5 mature trees per km² of that forest, ~2 m³ each; 300 years to regrow |
| Getting it | deep shaft mine with drainage: 20 kg ore per miner-day | shaft or pit: 10 kg ore per miner-day, double tool wear | pick it up and haul it | felling ×5 labour; steel tools needed |
| Working it | too hot to melt in medieval furnaces. Crush and wash (8 worker-days per 100 kg ore); a master smith forge-welds the grains at white heat (10 skilled days per kg) | crucible smelting under water-powered bellows, 3 firings; alloyed 1 : 10 into steel ("adamant steel"), or ground to an edge with emery | forged like steel, with care | season 10 years; worked like oak at 3× labour |
| Uses | mail and plate at 0.4× weight, blades, regalia, royal treasure | edges, armour plates, anvils and dies, mining picks (+50 % rock-mining rate) | prestige blades, regalia | ship keels and hulls (ship life ×2), castle gates, mill shafts, great bows, siege engines |
| Value | 90,000 d/kg (~10× gold); ore 60 d/kg | 40,000 d/kg (~5× gold); ore 20 d/kg; adamant steel 4,000 d/kg | 150 d/kg | 600 d/m³ (~25× oak) |
| Hooks for the war doc | weight ×0.4, protection ×1.5 | weight ×1.2, protection ×2.5, edge ×3 | edge ×1.3 | – |

Deep mining and master smiths are natural hooks for dwarves later: a per-people skill multiplier on these recipes.

## 4. Production

### 4.1 Recipe format
A recipe is one **batch**: inputs, labour, land/building/animal needs, outputs, season and climate rule.
Batches scale linearly. Field and grove recipes are **per hectare per year**. Labour is in worker-days (8–10 h
of an adult); *skilled* days need a craftsman (smith, weaver, miller, mason). Fuel is given as firewood-equivalent
and can be paid in charcoal, coal or peat by their heat factor.

```
recipe  smelt_iron
  in     iron_ore 100 kg, charcoal 120 kg
  labour 3 wd + 2.5 skilled
  needs  building bloomery (1 batch/day)
  out    iron 13 kg
  season any; climate –
```

### 4.2 Farming

**Crops by regime.** The crop model gives one grain regime per cell and its harvest. Settlements read that
cell's **`LastYield` (t/ha) as an index of the season** and apply each crop's factor:

`harvest_kg = ha_sown × 1000 × LastYield[cell] × factor(crop, regime) × soil × distanceFactor × reapedShare`

(`distanceFactor` is `settlements.md` §3.2's walking-distance factor for the territory; `reapedShare` comes from
`population.md`'s `HarvestCapacityHa` against the hectares to reap. This document owns the harvest computation;
`settlements.md` §4.2 only books tithe and tribute on the result.)

| Regime | Rotation (default) | Winter field | Spring field | Factors (vs `LastYield`) |
|---|---|---|---|---|
| WinterGrain (temperate) | three-field: ⅓ winter, ⅓ spring, ⅓ fallow | wheat (rye on poor/boreal soils) | barley, oats, pulses | wheat 1.0, rye 1.0 (×1.15 where fertility < 0.9), barley 0.95, oats 0.75, pulses 0.7 |
| WinterGrain, Mediterranean biome | two-field: ½ autumn-sown, ½ fallow | wheat, barley | (pulses on part of the fallow) | wheat 1.0, barley 1.0, pulses 0.7 |
| SpringGrain (north, continental) | infield/outfield: ⅔ spring grain, ⅓ fallow | – | barley, oats, spring wheat, pulses | barley 1.0, oats 0.8, wheat 0.8, rye 0.85, pulses 0.7 |
| SummerGrain (monsoon) | annual cropping, no fallow | – | millet; rice on wet ground; pulses (soy) | millet 1.0, rice 2.0 (paddy), pulses 0.7 |
| None (too dry) | irrigated oasis plots only (need river or spring) | – | barley/wheat at a fixed 1.0 t/ha × soil, dates | – |

The spring field in a WinterGrain cell shares the season's outcome. It is sown around Month 3–4 and harvested
20 days after the winter crop. **Sowing** takes seed out of stock on the crop model's sowing day (`Stage` goes
from Fallow to Emergence). **Reaping** must be done within 20 days of harvest. Unreaped grain loses 1 % a day,
which drives harvest-time labour demand in `population.md`. Harvest labour (`HarvestDaysPerHa`): winter grain
8 wd/ha (sickle: reap and bind 6, cart 2, from the wheat breakdown below), spring grain 6 wd/ha (scythe, about
twice the sickle's cutting speed). The other docs can read
`seedReturn = harvest / seed`.

**Seed, labour, draught (per ha sown).** Medieval manuals and accounts sowed wheat and rye at about 2 bushels
an acre (2–4 in Kent) and barley, oats and beans at about 4. Oats went up to 8 on rich marsh. Recorded returns:
wheat 3–5 to one, barley 3–4, oats 2–3. Norfolk gross yields were 13–16 bu/acre for wheat (≈0.8–1.0 t/ha) and
15–17 for barley. The game's numbers below reproduce these with the crop model's 0.6–1.0 t/ha.

| Crop | Seed kg/ha | Labour wd/ha | Ploughings | Straw kg/kg grain |
|---|---|---|---|---|
| wheat, rye | 160 / 150 | 30 | 2 after fallow (a 3rd if labour allows) | 1.2 / 1.5 |
| barley | 200 | 22 | 1–2 | 1.0 |
| oats | 200 | 20 | 1 | 1.2 |
| pulses | 180 | 20 | 1 | 1.0 (haulm) |
| millet | 15 | 40 (hoeing) | 1 | 1.5 |
| rice (paddy) | 80 | 200 (puddling, transplanting, water) | 1 | 1.0 |

The labour for wheat breaks down as: ploughing and harrowing 12, sowing 1, weeding 1, manure carting 3, reaping
and binding 6 (five men reap and bind 2 acres a day), carting 2 and threshing 5 (about 150 kg per worker-day).

**Ploughing capacity.** A heavy 8-ox team ploughs about 0.4 ha a day, so one ploughing costs **20 ox-days per
ha**. A light ard with a yoke of oxen does about 0.25 ha a day (the Roman *iugerum* was defined as one yoke's day
of ploughing), so it costs **8 ox-days per ha**. Heavy ploughs are used on temperate forest, rainforest, wetland
and grassland soils; ards on Mediterranean, steppe, savanna and oasis soils. Ploughing days are days with
`TMean > 0`, `snowSwe < 5` and `soilRel < 0.95`, about 170–180 a year in the heartland. Three-field arable needs
(2 + 1)/3 = 1 ploughing per ha per year, so one team works ~72 ha, which is Walter of Henley's ploughland of
160–180 acres. Rule of thumb: **oxen needed ≥ arable ha ÷ 9** (heavy plough). A horse counts as 1.5 oxen but
eats 2.5 kg of oats each working day. Walter of Henley put a horse's ration at a sixth of a bushel of oats a night. Working oxen get
1.5 kg of oats or pulses a day on top of hay.

**Soil.** Each settlement keeps a `soil` factor (0.6–1.15) on its arable:
- New land starts at 1.15. Ploughed-up meadow or forest has stored fertility.
- Each year: `soil += 0.1·(target − soil)`.
- `target = 0.8 + 0.15·min(1, LU/0.5) + 0.05·min(1, pulsesShare/0.2) + 0.05·[fallow ≥ ⅓] − 0.1·[no fallow]`.
- `LU` is manure livestock units per arable ha (after Campbell: horse 1.0, adult cattle 1.2, young cattle 0.8,
  sheep and pigs 0.1).
- Marling or liming (2 t lime per ha, once per ~15 years) adds +0.1. At Ebony, marled oats yielded 34.6 bu/acre
  against 22.2 unmarled (Mate).
- Monsoon paddy keeps its soil at 1.0, because flood silt renews it.

Result: an old village with few animals slides toward 0.8, and a new daughter village gets ten good years.
This is the design's only soil-fertility rule: the value is stored once, in the settlement record's `Soil` byte
(`settlements.md` §9.2), and `settlements.md` §4.4 defers to it.

**Meadow and hay.** Hay is mown around Month 6–7. `hay t/ha = min(2.5, 3.0 × Pasture[cell] × fertility)`
(≈1.5–2 t/ha). It takes 10 worker-days per ha, mowing and making included. The meadow aftermath is then grazed.
Meadow was scarce and dear (about 5–20 % of the arable), and peasants wintered stock partly on straw. Plan for
**≈1 ha of meadow per household** in the heartland, scaled by winter length (§4.3).

**Other land uses (per ha per year unless noted)**

| Recipe | Output | Labour | Climate / needs |
|---|---|---|---|
| `garden` | 5 t vegetables | 150 wd | any farmed cell; ≈0.2 ha per household |
| `orchard` | 3 t fruit | 40 | temperate/Mediterranean; 8 years to bear |
| `vineyard` | 2,000 L wine (press included) | 120 + press | growing degree-days (base 10 °C) ≥ 1,000, winter min > −20 °C; yield × the cell's season factor |
| `olive_grove` | 300 kg olive_oil (±30 % alternate years) | 50 + press | Mediterranean, winter min > −8 °C; 10 years to bear |
| `date_grove` | 3 t dried_fruit + an under-crop of barley | 150 | desert/savanna oasis with river or spring |
| `flax_field` / `hemp_field` | 400 kg flax / 500 kg hemp | 100 / 80 | arable or garden; flax likes cool, moist land |
| `mulberry_silk` | 285 m² silk (20 kg raw silk) | 300 wd + 570 skilled | subtropical/monsoon/warm Mediterranean |
| `bees` (per skep) | 6 kg honey | 1 | any flowering land except tundra, desert, glacier |

### 4.3 Livestock and herds
Each settlement or clan keeps up to 6 herd slots. Each slot holds `young`, `females`, `males` (oxen, wethers,
geldings) and a `condition` value from 0 to 1.

| Species | GU | Mature (yr) | Births per adult female/yr (months) | Mortality young / adult per yr | Yearly products | Slaughter yield |
|---|---|---|---|---|---|---|
| cattle | 1.0 | 3 | 0.65 (3–5) | 15 % / 5 % | cow 550 L milk | 110 kg meat, 1 hide, 12 kg tallow |
| oxen | 1.3 | castrated at 3 | – | – / 4 % | 160 draught days | 140 kg meat, 1 hide, 15 kg tallow |
| horse | 1.2 | 4 | 0.5 (4–6) | 15 % / 5 % | mare 250 L milk (nomads); draught ×1.5; pack 100 kg | 120 kg meat (where eaten), 1 hide |
| warhorse | 1.5 + 4 kg oats/day | 6 (trained) | – (bred at studs from horses) | – / 6 % | cavalry mount | – |
| sheep | 0.2 | 1.5 | 0.8 (2–4) | 25 % / 12 % | 0.7 kg wool; ewe 30 L milk where milked | 12 kg meat, 0.1 hide, 1.5 kg tallow |
| goat | 0.18 | 1 | 1.3 (2–4) | 20 % / 10 % | 100 L milk; browses scrub/forest at ×1.5 | 12 kg meat, 0.1 hide |
| pig | 0.3 | 1 | 7 weaned (3 and 9) | 25 % / 10 % | – | 45 kg meat (salted as bacon), 0.1 hide |
| poultry | 0.01 | 0.5 | 7 (4–6) | 40 % / 30 % | 100 eggs → 7,000 kcal; 10 kg grain feed | 1 kg meat |
| camel | 1.4 | 5 | 0.4 (12–3) | 15 % / 4 % | 800 L milk to people; pack 150–200 kg; drinks every 7–10 days | 200 kg meat, 1.5 hide, 20 kg tallow |

Anchors: Walter of Henley expected two cows on salt-marsh pasture to give a wey of cheese a year plus half a
gallon of butter a week. On ordinary pasture it took three cows, and 20 ewes matched two cows. A sow could
farrow twice a year with 7 piglets each time (the game uses the more realistic 7 weaned a year). A hen gave 115
eggs. A fleece weighed about 1.5 lb. Camels give roughly 1,250–1,950 kg of milk per 9–18-month lactation.

**Forage and the `Pasture` index.** One **grazing unit (GU)** needs 6 kg of dry matter a day (a 250 kg cow at
about 2.4 % of body weight). Five sheep make 1 GU.

```
usable forage (kg DM/day) = Σ landUse ha × 12 × Pasture[cell] × useFactor(landUse) × access(snow)
useFactor (cleared land): pasture/common 1.0, meadow aftermath 0.5, fallow 0.5, stubble (60 days after harvest) 0.3,
                          wood-pasture 0.3
useFactor (uncleared natural range: nomad ranges, unclaimed land) = graze(biome):
       grassland 1.0, steppe 0.85, alpine 0.8 (summer), wetland 0.8, savanna 0.7, Mediterranean 0.6,
       beach 0.4, temperate forest 0.35, rainforest/subtropical 0.3, tundra 0.3, boreal 0.2, desert 0.08
pigs: + 2 kg mast per pig per day in woodland, Months 9–11 (pannage)
```

With a typical growing-season `Pasture` of about 0.6 on grassland, a cow needs about 1 ha of summer grazing
plus winter hay. **Winter feeding** starts when forage falls below need. Hay is fed at 7 kg per GU-day for a
full ration, or 4.5 kg hay + 3 kg straw for a thin one. Working oxen and horses get grain on working days.

**Condition, hard winters and drought.**
- Daily: `intake = (forage + hay·0.85 + straw·0.4 + grain·0.87) / need`, and
  `condition += 0.01·(min(intake, 1.5) − 1)`, clamped to 0..1.
- Snow: `access = clamp(1 − (snowSwe − 30)/90, 0.05, 1)` for cattle, sheep and goats. Horses paw through snow,
  so for them `clamp(1 − (snowSwe − 60)/150, 0.1, 1)`, and sheep grazing behind horses get the horse value.
- Ice crust: a day with `TMax > 0` while `snowSwe > 20`, followed by frost, multiplies access by 0.3 for 15 days.
- Drought: shows up through `Pasture` (soil water) and through water: desert and steppe herds without a river
  or well within reach take the dry-cell penalty, except camels.
- Starvation deaths per day: `0.004 × (1 − condition/0.5)` when condition < 0.5. Births are multiplied by
  `min(1, condition/0.4)`. Young animals die faster (×1.5), and newborns die when `TMin < −25 °C` without shelter.
- Calibration: about 60 days at condition ≈ 0.1 kills ~20 %. That matches Mongolian zud winters: about 17 % of
  the national herd died in 2009–10, and in one Altai district 79 % (1997/98) and 84 % (2008/09) of animals
  survived.

**Settled herd management (defaults; settlement logic may override).**
- Keep 1 bull per 20 cows. Geld spare bull calves into oxen at 3.
- In Month 11, cull to the **winter carrying capacity**:
  `(hay stock + 0.4·straw stock) / (winterDays × 7 kg) + winter grazing`. The cull goes into `meat` and
  `salt_meat` (the autumn slaughter of medieval records). A species under the culture's food taboo (`culture.md`
  `FoodTaboos`, e.g. horses never eaten) is not culled for meat: it is sold or kept, and its hides and tallow
  come only from natural deaths.
- Shear in Month 6. Dairy in Months 4–10: surplus milk becomes cheese and butter.

### 4.4 Pastoral nomads
A clan is a mobile `Camp`. Each month it picks the best forage cell within its seasonal range (the movement rule is
`founding.md` §8.3's). Mongolian herders move 100–150 km between seasonal camps. The clan's forage comes from the
cell it is in, and dung serves as fuel. Its herd lives in the same `Herds` slots (§7) as a village's.

| Clan type | Default herd per household of 5 (≈ sheep-units, SU = GU × 5) | Diet supplied |
|---|---|---|
| Steppe herders / horse lords | 60 sheep, 30 goats, 6 cattle (yak in mountains), 8 horses ≈ 165 SU | dairy and kumis 50 %, meat 20 %, bought grain 25 %, other 5 % |
| Desert camel tribe | 10 camels, 40 goats, 20 sheep, 2 horses ≈ 140 SU | camel milk 45 %, meat 10 %, dates and grain 40 % |
| Forest hunter band | no herd (dogs) | game and fish 70 %, gathered food 15 %, bought grain 10 % |

- **Benchmark:** surveyed Altai households of 5.5 people held about 111 animals: 59 sheep, 38 goats, 7 yaks and
  6 horses, roughly 30 SU per person. **Below ~10 SU per person a household cannot live by herding.** It drops
  out: it settles down (a founding hook), works for a rich clan or raids. Above ~60 SU per person it is rich.
- **Herd growth:** small stock grow about 18 % a year net before offtake in a normal year. Nomads eat or sell
  about 15 % a year, so herds creep up in good years and crash in zud years. Grazing need: about 1–2 km² of good
  pasture per household over the year (1–3 people/km² at full stocking); whole ranges, with poor ground, winter
  limits and reserve pasture, average 0.3–0.6 people/km² (`founding.md` §8.2, which sizes ranges). A clan's
  `HouseholdCapacity` (`settlements.md` §4.3) is `SheepUnits ÷ 150`, i.e. 30 SU per person.
- **Sales and purchases per household per year (defaults for trade):**
  - They sell about 8 sheep, 0.5 horse, 8 kg wool, 10 kg felt, 2 hides and some cheese and butter. Desert tribes
    also sell salt, dates and caravan carriage.
  - They buy about 300 kg of grain (millet, wheat or barley), 3 kg of iron goods (knives, cauldrons, arrowheads,
    bits), 5 m² of cloth and some luxuries.
  - In value the two roughly balance (8 sheep ≈ 112 d against 300 kg grain ≈ 90 d), so trade and raiding pay.

### 4.5 Woodland, hunting, fishing

| Activity | Rate | Notes / hook |
|---|---|---|
| Wood growth (sustainable) | 3.3 m³/ha/yr × growth(biome) ≈ 2.1 t air-dry/ha in temperate forest | growth: rainforest 1.3, subtropical 1.2, temperate 1.0, boreal 0.5, Mediterranean 0.5, wetland 0.4, savanna 0.3, grassland/steppe 0.15 (copses and hedges), tundra 0.05 |
| `cut_firewood` | 1 t per worker-day | per household ≈ 1.7 ha of woodland for fuel plus 0.1 ha for timber |
| `fell_timber` | 1 m³ timber + 300 kg firewood per 1.5 wd | |
| `cut_peat` | 800 kg per wd, Months 5–8 (dried in summer) | wetland, boreal, tundra |
| `clear_land` | forest 80 wd/ha (yields ~150 m³ wood); scrub 30; break grassland sod 3 heavy ploughings + 5 wd | estimates |
| `hunt` | ≈3 kg game per hunter-day while game is plentiful | sustainable game per km²/yr: temperate forest 30 kg, wetland 30, savanna 25, grassland/steppe 15, boreal 10, tundra 5 |
| `trap_furs` | sustainable pelts per km²/yr: boreal 2, temperate 1, tundra 0.5 | |
| `fish_boat` | 50 kg per boat-day (4 crew) × sea richness; ×4 during seasonal runs (herring, cod) of about 6 weeks; ~150 sea days/yr | |
| `fish_shore` | 4 kg per worker-day (weirs, traps, nets) × lake/river richness | |
| `fishpond` | 150 kg/ha/yr | |

Sea richness: cold northern shelf seas 1.5, open coast 1.0, warm Mediterranean 0.6. The Scania herring fishery
used undecked boats with 3–6 men carrying up to 2 lasts (about 24,000 herring).

Game and fish each have a **local stock (0..1)** per settlement area. Harvest scales with it, and it regrows
30–40 % a year (logistic), so over-hunting and over-fishing emerge on their own.

### 4.6 Secondary chains
| Recipe | Inputs | Labour | Needs | Output |
|---|---|---|---|---|
| `mill_quern` | 25 kg grain | 1 wd | – | 22.5 kg flour (10 % bran goes to pigs and poultry) |
| `mill_water` / `mill_wind` | 500 kg grain per mill-day | 1 skilled | watermill (river) / windmill | 450 kg flour; the miller keeps a toll of 1/16 |
| `mill_horse` | 200 kg grain | 1 wd + 2 horse-days | horse mill | 180 kg flour |
| `bake` | 100 kg flour, 30 kg firewood | 1.2 skilled | oven | 135 kg bread |
| `malt` | 100 kg barley or oats, 20 kg firewood | 1 wd; 10 days | malthouse or household | 80 kg malt |
| `brew_ale` | 100 kg malt, 30 kg firewood | 2 wd | brewhouse or household | 200 L ale + draff (feed worth 30 kg oats) |
| `brew_mead` | 25 kg honey | 1 wd; 60 days | – | 75 L mead |
| `make_wine` (fruit) | 1 t fruit | 3 wd | press | 600 L cider (as `wine`, 400 kcal/L) |
| `kumis` | 100 L mare's milk | 0.5 wd | – | 100 L kumis |
| `cheese` | 100 L milk, 1 kg salt | 0.5 wd | dairy | 10 kg cheese |
| `butter` | 100 L milk, 0.5 kg salt | 0.5 wd | dairy | 4.5 kg butter + 6 kg skim cheese |
| `salt_meat` | 100 kg meat, 10 kg salt | 1 wd | – | 85 kg salt_meat |
| `salt_fish` | 100 kg fish, 25 kg salt, 0.5 barrel | 2 wd | coast | 55 kg salt_fish |
| `dry_fish` | 100 kg fish | 1 wd | Months 2–5, TMean −5…+5 °C, coast | 50 kg salt_fish (dried) |
| `tan` | 1 hide, 2 kg lime, bark (woodland) | 2 wd + 1 skilled; **9 months** | tannery by water | 9 kg leather (a sheepskin is 0.1 of this) |
| `parchment` | 0.1 hide (1 skin), 0.3 kg lime | 0.3 skilled | – | 1 parchment |
| `felt` | 10 kg wool | 4 wd | – | 9 kg felt |
| `weave_wool` | 10 kg wool | 25 wd (cleaning, carding, spinning) + 5 skilled | loom; fulling mill or 2 wd foot-fulling | 12.5 m² wool_cloth |
| `weave_fine` | 10 kg wool, 1 kg dyes | 30 wd + 12 skilled | loom, fulling mill, dyehouse | 9 m² fine_cloth |
| `weave_linen` | 3 kg flax | 15 wd + 5 skilled | loom | 10 m² linen |
| `charcoal` | 1 t firewood | 5 wd; 10 days | woodland | 200 kg charcoal |
| `burn_lime` | 1 t limestone/chalk (deposit), 700 kg firewood (or 300 kg coal) | 2 wd | kiln | 560 kg lime |
| `make_brick_tile` | clay (dug, 3 wd), 1.5 t firewood | 8 skilled | kiln | 1,000 brick_tile |
| `make_glass` | sand, 2 t firewood (fuel and potash ash) | 10 skilled | glasshouse | 100 kg glass |
| `smith_tools` | 6 kg iron, 0.5 kg steel, 12 kg charcoal, 0.02 m³ timber | 3 skilled | smithy | 1 tools |
| `smith_plough` | 8 kg iron, 0.15 m³ timber, 10 kg charcoal | 3 skilled | smithy | 1 plough |
| `make_wagon` | 0.6 m³ timber, 20 kg iron | 15 skilled | wright | 1 wagon |
| `cooper` | 0.06 m³ timber, 1 kg iron | 1 skilled | – | 1 barrel |
| `household_goods` | 0.15 m³ timber, 2 kg iron, clay | 4 wd + 4 skilled | – | 1 household_goods |
| `build_boat` | 3 m³ timber, 40 kg iron, 100 kg hemp, 20 m² linen | 100 skilled | coast or river | 1 boat |
| `build_ship` | 60 m³ timber, 1.5 t iron, 3 t hemp, 400 m² linen, 200 kg tallow | 3,000 skilled | shipyard (coast) | 1 ship |
| `make_arms` | 2 kg iron, 0.5 kg steel, 10 kg charcoal, 0.03 m³ timber, 1 kg leather | 3 skilled | smithy | 1 arms |
| `make_bow` | 0.02 m³ timber (yew/ash/elm), 0.1 kg iron | 2 skilled | – | 1 bow |
| `light_armour` | 6 m² linen, 1.5 kg iron | 4 wd + 3 skilled | – | 1 light_armour |
| `heavy_armour` | 15 kg iron, 3 kg steel, 60 kg charcoal, 2 kg leather | 80 skilled | armourer | 1 heavy_armour |
| `write_book` | 60 parchment, 0.5 kg leather, 0.01 m³ timber | 120 skilled | scriptorium | 1 book |
| `jeweller` | 0.05 kg silver, 0.002 kg gold, 1 gems | 10 skilled | – | 1 jewellery |
| `breed_warhorse` | 1 horse foal of a stud line, 2 years of feed and training | 200 skilled | stud | 1 warhorse |

### 4.7 Mining and metals
Ores were bulky, so smelting happens at or near the mine. A mine is a `Camp` or a mining village on a deposit.

| Recipe | Rate / inputs | Output |
|---|---|---|
| `mine_iron_ore` | 1 wd (bog ore / rock) | 150 / 60 kg iron_ore |
| `smelt_iron` (bloomery) | 100 kg ore, 120 kg charcoal, 3 wd + 2.5 skilled; 1 batch a day | 13 kg iron (bloom ≈20 % of ore, then refined) |
| `smelt_iron_water` | same, 4 batches a day, labour −30 % | needs a water-powered bloomery |
| `make_steel` | 10 kg iron, 15 kg charcoal, 3 skilled | 8 kg steel |
| `mine_copper_ore` → `smelt_copper` | 40 kg per wd → 100 kg ore + 60 kg charcoal + 3 wd + 1 skilled | 2.5 kg copper |
| `stream_tin` → `smelt_tin` | 0.5 kg per wd → 100 kg + 40 kg charcoal + 2 skilled | 60 kg tin |
| `cast_bronze` | 90 kg copper, 10 kg tin, 50 kg charcoal, 3 skilled | 98 kg bronze |
| `mine_lead_ore` → `smelt_lead` | 8 kg washed ore per wd → 100 kg + 50 kg firewood + 2 wd | 60 kg lead + silver at the deposit grade (default 0.05 % → 0.03 kg); refining it takes 2 skilled + 30 kg charcoal |
| `wash_gold` | placer: 1 t gravel per wd; vein: 100 kg per wd + crushing 5 wd/t | gold at grade (default 1 g/t) |
| `mine_coal` | 1 wd | 500 kg coal |
| `quarry_stone` | 1 wd (+3 skilled per t for dressed ashlar) | 1 t stone |
| `salt_brine` | brine spring: 3 t firewood (or 1.2 t coal, 3.5 t peat), 15 wd, lead pans | 1 t salt |
| `salt_sea_boil` | cool coasts (sand-washed brine): 5 t firewood or peat, 25 wd | 1 t salt |
| `salt_solar` | warm dry coasts and salt flats: 0.03 ha of pans for the season, 4 wd; only months with TMean > 18 °C and little rain | 1 t salt |
| `mine_rock_salt` | 1 wd | 200 kg salt |
| `find_gems` | 1 chance per 200 wd of mining or washing in gem-bearing deposits (seeded RNG) | 1 gems |

The bloomery numbers follow the record: charcoal and ore went in at roughly equal weights, good ore gave at best
~20 % as bloom, late 14th-century blooms averaged ~15 kg (Weardale's nearer 2 cwt), and Bedburn made about 6
blooms a week in 1408. That works out to ~0.65 worker-days (≈1 d) per kg of iron, consistent with 1.5–1.6 d/kg.

Silver from argentiferous lead is often worth more than the lead itself, which is why such mines were worked.
Brine needs about 3 t of water evaporated per tonne of salt, and open-pan heat efficiency was low; the fuel
figures are estimates on that basis.

## 5. Consumption

### 5.1 Diet supply (`population.md` sets kcal; this doc says which foods supply them)
Default shares of household kcal, middling tier:

| Diet | Grain (bread, pottage) | Drink | Pulses | Dairy | Meat & fish | Veg & fruit | Fats, oil, honey |
|---|---|---|---|---|---|---|---|
| Temperate settled | 65 | 10 ale | 5 | 8 | 6 | 4 | 2 |
| Mediterranean | 58 | 10 wine | 8 | 4 | 5 | 7 | 8 olive_oil |
| Monsoon | 78 rice/millet | 3 | 6 | 1 | 5 (fish) | 6 | 1 |
| Boreal / north coast | 45 | 5 | 2 | 15 | 25 (fish, game) | 5 | 3 |
| Steppe nomad | 25 (traded) | 10 kumis | – | 40 | 20 | 2 | 3 |
| Desert nomad | 30 (grain, dates) | – | – | 45 | 10 | 10 | 5 |
| Forest hunters | 10 | – | – | – | 70 | 15 | 5 |

**Culture (review addition):** the settlement's culture shifts these shares by `culture.md` `DietShift`
(±5–10 points between `DietGroup`s, renormalised), picks which drink grain or milk goes to (`DrinkChoice`: `ale`,
`mead`, `kumis`, `wine`), and removes tabooed resources (`FoodTaboos`: resource ids such as `fish`, `game`,
`ale`, or species ids whose `meat` is not eaten); a tabooed food is skipped in the pantry refill and in the
substitution order below, never eaten even in famine.

Grain, ale and pulses together give about 80 % of temperate kcal, in line with the cereal-heavy peasant diets of
c. 1300 described by Dyer. **Tier shifts:** poor households move 10 points from meat and drink into grain;
well-off households move 10 points from grain into meat and ale. **Substitution order** when a group runs
short: grain → pulses → dairy → meat and fish → vegetables → seed corn (an explicit decision) → famine foods
(`population.md` handles the health penalty). Ale costs grain: 1 kg of barley gives about 1.6 L of ale
≈ 650 kcal (≈20 %), plus draff for pigs. Ale is therefore a luxury of good years. Using the Oxford 1310
estimate, a five-person household would need about 1¼ gallons a day.

### 5.2 Non-food basket, per household per year (middling, temperate)
| Item | Amount | ≈ d | Notes |
|---|---|---|---|
| firewood | 1.1 t + 0.8 kg × HDD ≈ 3.5 t | 21 | or peat ×1.2 by weight, coal ×0.5; nomads burn dung. Matches Warde's ~1 m³ per person a year (England) |
| salt | 35 kg | 5 | ≈7 kg per person including preserving (estimate) |
| wool_cloth / linen | 10 m² / 5 m² | 120 / 50 | ≈2 m² of wool per person; often homespun from the household's sheep |
| leather | 3 kg | 15 | shoes (4–5 d a pair in 1266), harness |
| tallow | 4 kg | 10 | rushlights, candles |
| tools / plough irons | 0.1 set / 2 kg iron per plough | 3 / 3 | wear |
| household_goods | 0.05 | 3 | |
| house upkeep | 0.3 m³ timber, 150 kg straw | 9 | rethatching cycle |

That is about 240 d a year. **Tiers:** poor ×0.5, well-off ×2, burgher ×2.5 plus 3 m² fine_cloth, 50 L wine and
0.2 kg spices, lord ×10 plus a warhorse, heavy armour and fine cloth. **Nomads:** 10 kg felt (a tent cover of
about 60 kg renewed every 6 years), 2 hides, 3 kg iron goods, 5 m² cloth, 25 kg salt.

### 5.3 Building material bills (for `settlements.md`)
| Building | Materials | Labour |
|---|---|---|
| Peasant house (timber frame, wattle and daub, thatch) | 6 m³ timber, 3 t straw, 3 kg iron | 60 wd (20 skilled) |
| Stone town house | 40 t stone, 2 t lime, 4 m³ timber, 3,000 brick_tile, 20 kg iron | 300 (150 skilled) |
| Granary / barn | 10 m³ timber, 4 t straw, 5 kg iron | 80 |
| Watermill | 15 m³ timber, 200 kg iron, 2 t stone (millstones) | 500 (200 skilled) |
| Nomad tent | 60 kg felt, 0.4 m³ timber, 1 hide | 15 |

**House bill by material** (review addition; design estimates): the peasant house above is the timber-frame
default. A culture's building material (`culture.md` §5.1 `Material`, weighted by `MaterialPref` and limited by
what the land offers) swaps it for: **mud brick / rammed earth** 0.5 m³ timber (roof beams), 1 t straw, 2 kg
iron, 90 wd (earth is free); **stone** 25 t `stone`, 1 m³ timber, 2 t straw, 3 kg iron, 150 wd (40 skilled);
**turf** 1 m³ timber, 1 t straw, 2 kg iron, 70 wd; **reed** 1 m³ timber, 4 t straw (reed), 2 kg iron, 50 wd;
**hide/felt** the nomad tent.

## 6. Storage and spoilage
**Monthly loss** = `LossPerMonth × (1 + HeatSens·max(0, T − 10)) × humid × store × age`. `T` is the month's mean
temperature in the settlement's cell.

| Factor | Value |
|---|---|
| HeatSens | 0.06 for food (0 for metals, cloth, fuel) |
| humid | 1.3 when the cell is TemperateRainforest, SubtropicalForest or Wetland, or in a monsoon month |
| store | ×1 in the right store (granary, cellar, rick); ×2 without it |
| age (grain only) | ×(1 + max(0, stock / annual need − 1)): big hoards are old grain and spoil faster |

**Perishables** never sit in stock. Fresh milk, meat, fish, game, bread, ale and kumis go straight into the
household food ledger (§7) or into a preserving recipe in the same month. Meat keeps three times longer in frost.

| Store | Holds | Notes |
|---|---|---|
| granary (raised, dry, rat-proof) | grains, pulses, flour, malt | well-dried grain keeps 2–3 years. Medieval wheat storage cost about 2–3 % of value a month, rot was probably ≤ 10 % a year, and carry-over beyond a year was usually small (McCloskey & Nash) |
| cellar | cheese, butter, salt_meat, salt_fish, wine, oil, vegetables, fruit | wine turns after ~12 months; salted fish keeps about a year, dried fish for years |
| rick / barn | hay, straw | hay loses ~15 % over a winter |
| yard / shed | timber, firewood, stone, ores, coal | |
| warehouse | cloth, wool, hides, leather, metals, goods | moth 0.5 %/mo on wool items |
| strongroom | silver, gold, jewellery, books, spices, fantasy materials | no loss, but a target for theft and raids |

**Famine buffer.** Hot, humid storage without a granary loses ~3 % a month, a third of the grain in a year. A
temperate village with proper storage holds about **12 months of food plus next year's seed at harvest** and
reaches the next harvest with **0–15 % left**. One harvest at half of normal means hunger; two bad years in a row
mean famine unless the village trades or slaughters its herds. `settlements.md` and `population.md` read
`MonthsOfFood(s) = foodKcalInStock / monthlyNeed` and `SeedReserveKg(s)`.

## 7. Data structures (C# sketch, `Assets/Scripts/Core/Economy`)
```csharp
public enum ResCat : byte { Grain, Produce, Fodder, Livestock, AnimalProduct, Fish, Wild, Fuel, Building, Ore, Mineral, Metal, Textile, Drink, Food, Goods, Arms, Luxury, Rare }
public enum ResUnit : byte { Kg, Litre, Head, Piece, M2, M3, Tonne }
public enum StoreClass : byte { None, Granary, Cellar, Rick, Yard, Warehouse, Strongroom, Pen }
public enum DietGroup : byte { None, Grain, Drink, Pulse, Dairy, MeatFish, Veg, Fat }
[Flags] public enum ResFlags : ushort { Edible = 1, Feed = 2, Fuel = 4, Perishable = 8, Durable = 16, Live = 32, Strategic = 64, Luxury = 128, Seed = 256 }

public sealed class ResourceDef            // ~96 entries, loaded from a data table (CSV/JSON)
{
    public ushort Id; public string Key;   // "wheat"; Id is stable and saved
    public ResCat Cat; public ResUnit Unit; public StoreClass Store; public DietGroup Diet; public ResFlags Flags;
    public float KgPerUnit, KcalPerUnit, FeedDmPerUnit, FuelWoodEq;
    public float LossPerMonth, HeatSens, ShelfDays, WearPerYear;
    public float BaseValueD;               // pennies per unit, c. 1290–1340
    public ushort PreservedAs;             // meat -> salt_meat, milk -> cheese
}

public struct Amount { public ushort Res; public float Qty; }
public enum RecipeKind : byte { Field, Grove, Herd, Gather, Mine, Process, Craft }
// Recipe land type. Named FieldUse so it does not clash with settlements.md's LandUse (the land ledger, 6 uses).
// Mapping into that ledger: Arable ← Arable, Paddy, Oasis · Garden ← Garden, Vineyard, Olive, Orchard ·
// Built ← Pond, SaltPan · Meadow, Pasture, Woodland 1:1. FarmState keeps the ha of each specialised use.
public enum FieldUse : byte { None, Arable, Meadow, Pasture, Woodland, Garden, Vineyard, Olive, Orchard, Paddy, Oasis, Pond, SaltPan }

public sealed class Recipe
{
    public ushort Id; public string Key; public RecipeKind Kind;
    public Amount[] In, Out;               // per batch
    public float WorkerDays, SkilledDays, DraughtDays;
    public FieldUse Land; public float LandHa;
    public string Building; public float BatchesPerBuildingDay;   // building names are settlements.md's
    public float FuelWoodKg, TimeDays;     // fuel per batch; lag to output (tanning 270, malting 10)
    public ushort MonthMask;               // bit m = allowed in Month m+1
    public ClimateReq Climate;             // biome mask, regimes, min GDD10, winter Tmin range, coast/river, deposit type
    public byte CraftFamily;               // review: culture.md craft speciality this recipe belongs to (weaving, dyeing,
                                           // pottery, metalwork, woodcarving, masonry, leather, felt, horse breeding, boats,
                                           // gold and gems, basketry, brewing, glass, books, salt; 0 = none) → CraftBonus
}

public sealed class Species                // per-people hook: breed tables may differ by culture later
{
    public byte Id; public ushort ResourceId; public float LiveKg, Gu, MatureYears, BirthsPerFemale, YoungMort, AdultMort;
    public ushort BirthMonthMask; public float MilkLPerFemale, WoolKg, MeatKg, HideUnits, TallowKg;
    public float DraughtOxEq, PackKg, SnowDig, WaterDays;
    public ClimateReq KeepIn;              // review: where it can be kept (biome mask, min/max winter T, aridity):
                                           // camels arid and dry steppe; reindeer tundra/boreal; others
                                           // per §2.3 notes. culture.md reads it as a feasibility gate (customs, taboos, themes)
}

/// All settlements and camps in struct-of-arrays form (index s). ≈105 bytes per settlement → ~21 MB at 200k.
public sealed class Stockpiles
{
    public const int Inline = 16;          // a village rarely holds more than ~12 kinds
    public ushort[] Ids; public float[] Qty; public byte[] Count;   // [s * Inline + k]
    public int[] Overflow;                 // −1, or a block of 48 extra slots (towns and cities only)
    public ushort[] OvIds; public float[] OvQty;
    public float[] PantryKcal;             // food ledger: kcal set aside for this month
    public float[] FuelOwedKg;             // fuel burned since the month began
    public float Get(int s, ushort id) { /* linear scan of ≤16 slots */ return 0; }
    public void Add(int s, ushort id, float q) { }
    public float Take(int s, ushort id, float q) { return 0; }  // returns the amount actually taken
}

public sealed class Herds                  // SoA, 6 slots per settlement/clan: ≈100 bytes each
{
    public const int Slots = 6;
    public byte[] Species; public float[] Young, Females, Males, Condition;
}

public struct FarmState                    // per settlement; the ha come from Settlement.LandUse
{
    public byte Rotation;                  // ThreeField, TwoField, InfieldOutfield, Annual, Oasis
    public ushort WinterCrop, SpringCrop;  // resource ids
    public float WinterSownHa, SpringSownHa, ReapedShare;   // Soil is NOT here: it lives in the settlement record (settlements.md §9.2)
    public float GroveHa, PaddyHa, OasisHa;                 // specialised FieldUse ha inside settlements.md's Garden/Arable ledger
}
```

## 8. Update cadence and cost

**Daily** (≈40–60 float operations per settlement). This is the design's one daily food ledger;
`settlements.md` keeps only monthly mirrors for display and decisions:
- Subtract the day's kcal from `PantryKcal`: eaten = need (`population.md` `FoodNeedKgPerDay` × `RationTarget`),
  capped by the pantry; report it with `ReportEaten`.
- Add the day's fuel need to `FuelOwedKg`.
- For each herd slot: forage, hay draw and condition (8 ops). Milk goes to the pantry, or to a cheese/butter
  accumulator in summer.
- Check today's events against the cell: sowing (crop `Stage` change), harvest (`LastHarvestDay == doy`), haying,
  shearing, slaughter.

**Monthly** (≈300 ops):
- Spoilage over the slots; reconcile fuel.
- **Refill the pantry** from stock in diet-mix order, perishables first.
- Herds: births, deaths and ageing.
- Run crafts and processing recipes with the worker-days `population.md` assigns.
- Wear on durables.

**Yearly** (at the settlement's main harvest: winter grain where there is one): soil update, rotation and
sown-area plan, cull plan, grove ageing. **Harvest-day order** (event-driven, after the weather/crop daily step):
harvest by crop (§4.2) → set aside `SeedReserveKg` for next season's sown ha → `settlements.md` books tithe and
tribute → the rest goes into stock.

**Cost.** 200,000 settlements × ~50 ops ≈ 10 M ops per game day. At 30 days/s that is ~300 M simple ops/s,
parallel over cores. The monthly step adds ~60 M ops per month. Nothing searches the world. Each settlement reads
only its own weather cell (`Pasture`, `Snow`, `DayTMean/Min/Max`, `Soil`, `Crops.*`), and about 5 settlements
share one cell. The only randomness (gem finds, skyfalls) comes from seeded per-settlement RNG streams.

## 9. Interfaces
| Call / data | Returns | Used by |
|---|---|---|
| `ResourceCatalog.Id("wheat")`, `.Def(id)`, `.All` | definitions | all |
| `FoodValueKcal(id)`, `KgPerUnit(id)`, `BaseValueD(id)`, `IsEdible(id)` | per unit | population, economy |
| `GrainEquivalentKg(kcal)` | kcal / 3,300 | all |
| `Recipes.Producing(id)`, `Recipes.Using(id)`, `Recipes.Get(key)` | recipe lists | settlements, economy |
| `Farming.CropsFor(regime, biome)` | rotation, winter and spring crop, plough type | settlements, founding |
| `Farming.SeedRateKgPerHa(crop)`, `YieldFactor(crop, regime)`, `HarvestKg(...)` | §4.2 | settlements |
| `Farming.LabourPerHa(crop)`, `HarvestDaysPerHa(crop)` (8 winter grain, 6 spring grain), `OxDaysPerHa(crop, plough)`, `ReapingWindowDays = 20` | labour demand | population |
| `Farming.NetKcalPerArableHa(cell, rotation, soil)` | expected food per ha | settlements, founding (site choice) |
| `Land.NeedPerHousehold(cell, tier, diet)` | arable, meadow, pasture, woodland, garden ha | settlements, founding |
| `Herds.Gu(species)`, `ForageSupply(s)`, `WinterCarryingCapacity(s)`, `SheepUnits(s)` | herd state | settlements, founding (nomads settling) |
| `Baskets.DietMix(diet, tier)`, `Baskets.NonFood(cell, tier, lifestyle)`, `FuelPerDay(tMean)` | §5 | population, economy |
| `Storage.LossPerMonth(id, T, humid, hasStore)`, `MonthsOfFood(s)`, `SeedReserveKg(s)` | §6 | population (famine), settlements |
| `FoodStockKgGE(s)` (edible stocks as grain-eq, seed reserve and `religion.md`'s temple reserve `TempleStockKg` excluded), `ExpectedFoodIncomeKg(s, days)` (standing crop × cell condition + herd milk), `FuelSufficiency(s)` (0..1, fuel stock vs need) | as `population.md` asks | population |
| `Founding.Kit(lifestyle, regime, households, departureDoy)` | list of `Amount` + first-year draw on parent | founding |
| `Founding.EstablishedKit(cell, households)` | Year-1 "established village" stock per household: the middling animals of §"Key numbers" (1 ox, 1 cow + young, 8 sheep, 2 pigs, 6 poultry, 0.15 horse), 1 tool set, 0.25 plough, 1 `household_goods`, food to the first harvest + 20 %, spring seed for this year's sowing; houses and a granary/barn are taken as built | founding (§3.3) |
| `Nomads.DefaultHerd(type)`, `Nomads.TradeNeeds(clan)`, `Nomads.ViableSuPerPerson = 10` | §4.4 | founding, settlements, later politics |
| `BuildingBill(kind, material)` | §5.3; canonical materials (ids, units) and labour wherever §5.3 has a bill (houses by `culture.md` material); `settlements.md` §3.3 estimates the rest | settlements |
| `Species.KeepIn`, `Herds.Has(s, species)`, `Recipes.ByFamily(craftFamily)` (review) | where each species can be kept; recipe families | `culture.md` (feasibility gates, `CraftBonus`), `religion.md` (rule cost) |
| reads from `culture.md` (§4.1 effects, review) | `DietShift`, `DrinkChoice`, `FoodTaboos` (diet mix, pantry refill, cull plan), `CraftBonus` (+15 % output in the culture's craft family), `MaterialPref` (house bills), `HerdBias` (herd mix), `FeastShare` (festival-month feast after a good harvest) | — |
| reports to `culture.md` `OnEvent` (review) | drought harvest (< 50 % of normal), herd loss ≥ 30 % in a season, plenty (5 good harvests in 7 with stocks > 1 yr), `sky_iron` finds (also to `religion.md` holy sites) | culture, religion |

**Founding kit** (`Founding.Kit`, farming village, per household). When the party leaves is `founding.md` §5.3's
rule: in winter-grain country it leaves right after the harvest and sows winter grain before the window closes;
in spring-grain country it leaves in early spring and sows spring grain at once on broken grassland. In forest,
only a small cleared plot is ready in year 1, because clearing takes 80 wd/ha.

| Item | Amount | Why |
|---|---|---|
| seed | for the first sowing, ≈2 ha at that crop's rate: winter grain ≈ 320 kg (wheat) if the party leaves after harvest in a WinterGrain cell, otherwise spring grain ≈ 400 kg; the next season's seed comes from the first harvest or the parent | sowing |
| food | 550 kg grain-equivalent carried (6 months for ≈ 4.7 people; scale by the party's head count) plus 6–9 months drawn from the parent if it is within 2 days (`founding.md` §6.5; far leaps have only what they carry), fishing and hunting | first harvest is 4–16 months away |
| tools, plough | 1.5 tool sets (extra axes for clearing), ¼ plough | clearing, tillage |
| livestock | 1 ox, 1 cow, 4 sheep, 1 pig, 4 hens | plough team share, milk, wool, breeding stock |
| other | 20 kg salt, household goods; 1 wagon per ~1.5 households (≈1 t each) | |

Nomad clan kit: the default herd for its type (§4.4), one tent per household, and pack animals or carts.

## 10. Assumptions and open questions
**Assumptions**
- Bushel weights, prices for rye, millet, rice, pulses, salt, hay, fuel, metals other than iron and silver,
  furs, ships and boats, the gold:silver ratio, ale at 400 kcal/L, salt per person, sea fishing rates, clearing
  labour, salt-making fuel, and herd mortality are **estimates**. They are flagged here so they can be tuned
  against play.
- Spring crops in WinterGrain cells share the winter crop's season factor. Vines use the same factor.
- No gunpowder, no New World crops (potato, maize), no paper (parchment only), no hops at the start.
- Values are English and fixed. Regional price differences and import mark-ups come from markets later.

**Open questions for the owner**
1. Should the crop model run a second, spring-sown field per cell? It is cheap (42,000 cells) and would make
   spring crops respond to their own weather (e.g. a late cold spring).
2. How many mithril and adamantine deposits in the world? (Proposal: 3–8 and 5–10.) Should only certain
   peoples (dwarves later) be able to work them?
3. ~~Is horse meat taboo for settled peoples and eaten by nomads?~~ Answered (review): food taboos are
   per-culture customs (`culture.md` `FoodTaboos`), so some peoples eat horse and some never do.
4. Add reindeer herders for the tundra, donkeys and mules as their own animals, or hopped beer as a late
   "invention"? Each is cheap to add. (`founding.md` §8.1 already places reindeer herders on the tundra; until
   `reindeer` exists, tundra clans are hunter bands.) → **Decided (owner, Dec 2026):** `reindeer` added now (§2
   animals table); donkeys/mules and hopped beer later.
5. Should silver coin be a resource (minted money) from the start, or only bullion until the economy milestone?
   → **Decided (owner, Dec 2026)**, see `currency.md`: coin is not a stockpile resource; metal in coin form is tracked
   as money stock per settlement and market area, and `silver` stays bullion.

## 11. Sources
- Campbell & Overton Norfolk yields, Campbell crop shares, 1288–1315 grain prices and fleece weight (≈1.5 lb), in
  J. Munro, agrarian history lecture notes, Univ. of Toronto — https://www.economics.utoronto.ca/munro5/07agrmd2.pdf
- M. Mate, "Medieval Agrarian Practices: The Determining Factors?", *Agricultural History Review* 33 (1985): seed
  rates, yields, marling — https://www.bahs.org.uk/AGHR/ARTICLES/33n1a2.pdf
- E. Schneider, Nuffield Discussion Paper 90 (2011): seed rates — https://www.nuff.ox.ac.uk/economics/history/Paper90/schneider90.pdf
- W. H. R. Curtler, *A Short History of English Agriculture* (1909), quoting Walter of Henley and the anonymous
  *Husbandry*: seed, yields, dairy, feed, reaping, threshing, pigs, hens — https://www.gutenberg.org/files/16594/16594.txt
- UC Davis, list of medieval prices (livestock, ale, wine, cloth, tools, arms, spices, books, wages) — https://medieval.ucdavis.edu/120D/Money.html
- L. F. Salzman, *English Industries of the Middle Ages*: iron, blooms, coal, stone, tiles, glass, cloth, tanning,
  brewing — https://gutenberg.org/cache/epub/48588/pg48588-images.html
- Medieval English ale recreation, citing J. Bennett (Clare household, Oxford 1310 prices and yields) — https://www.cs.cmu.edu/%7Epwp/tofi/medieval_english_ale.html
- D. McCloskey & J. Nash, "Corn at Interest", *American Economic Review* 74 (1984): storage cost, rot, carry-over — https://deirdremccloskey.com/docs/graham/nash.pdf
- P. Warde, *Energy Consumption in England* (firewood per person, woodland increment, draught animals) — https://histecon.fas.harvard.edu/energyhistory/data/Warde_Energy%20Consumption%20England.pdf
- Bloomery (yields, bloom sizes, charcoal ratio) — https://en.wikipedia.org/wiki/Bloomery
- Lkhagvadorj et al., *Journal of Arid Environments* (2012): Altai herder households, zud survival, migration — https://www.uni-goettingen.de/de/document/download/cf7077de4ddfb112095d04bc27b3c3a9.pdf/Lkhagvadorj%20et%20al.%202012%20-%20J%20Arid%20Env.pdf
- Zud (Mongolian winter disasters, losses) — https://en.wikipedia.org/wiki/Zud
- FAO, camel milk production — https://www.fao.org/4/x6528e/x6528e02.htm
- Scania herring fishery (boats, crews, lasts) — https://www.herripedia.com/scania-fishery/
- Mills Archive, medieval mills (multure tolls) — https://new.millsarchive.org/from-quern-to-computer-the-history-of-flour-milling/7
- Jugerum (a yoke's day of ploughing) — https://en.wikipedia.org/wiki/Jugerum
- Penny (English coin) (1/240 Tower pound, sterling) — https://en.wikipedia.org/wiki/Penny_(English_coin)
- Hay (feed intake) — https://en.wikipedia.org/wiki/Hay
- Economics of English agriculture in the Middle Ages (mills, land use) — https://en.wikipedia.org/wiki/Economics_of_English_agriculture_in_the_Middle_Ages
- C. Dyer, *Standards of Living in the Later Middle Ages* (peasant diet and budgets; background) — https://www.cambridge.org/core/books/standards-of-living-in-the-later-middle-ages/peasant-living-standards-modelling-the-peasant-economy/A0AAFEDA5E2E79616FE9A0E5DD05393C
