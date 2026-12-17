# Resources, long-distance trade and roads (first slice, Dec 2026)

Owner's direction: resources sit where they occur, what a village, town or city can reach must matter, trade needs
roads, and the settlements build those roads among themselves. This is the first working version; prices, real goods
stocks and craft recipes from `resources.md` come with the economy milestone.

## Where resources are (`Core/Economy/ResourceMap.cs`, 16 km grid)

| Good | Where | Need (per household a year) | Carried overland (water ×6) |
|---|---|---|---|
| salt | warm dry coasts (sun-dried pans), cool coasts (boiled), salt flats, rare brine springs / rock salt | 1 unit (≈ 35 kg) | 300 km |
| iron | ore bodies in patches of hilly country; bog iron in wetland and northern forest | 1 (tools, plough irons) | 600 km |
| timber | forests (less in scrub, savanna, grassland) | 1 (firewood, repairs) | 40 km |
| stone | hills and mountains; field stone everywhere a little | building only | 30 km |
| cloth (wool) | open grazing land | 1 (+0.5 per non-farming household) | 1,500 km |
| fish | sea coasts, lakes, big rivers | towns: 0.6 per non-farming household | 250 km |
| horses, furs, wine, silver | steppe and cool grassland; boreal forest and tundra; Mediterranean and warm dry lands; patches in high mountains | burghers' luxuries | 800–5,000 km |
| mithril, adamantine, ironwood | 3–8 and 5–10 finite deposits in the highest ranges / mountain belts; old-growth rain and subtropical forest | rich towns | worldwide |

A place reaches everything within a day's walk (22 km). A household with full access makes a few units a year
part-time (salt 4, iron 3, timber 3, cloth 1.6, …). A market pools what its villages make and need; a village with
no market within half a day trades through the nearest market within ~3 days (pedlars).

## What access does

- **Iron:** harvests × (0.93 + 0.07 × iron met): tools and ploughshares.
- **Salt:** food spoilage × (1 + 0.6 × salt missing).
- **Warmth:** firewood (straw, dung and peat stand in for at least 60 %) and cloth (homespun covers at least 50 %)
  set the cold part of winter mortality (`population.md` §3.2 `FuelSufficiency`).
- **Stone and timber:** walls and great temples cost up to 60 % more without stone in reach; temples, palisades and
  harbours likewise without timber.
- **Rushes:** a settlement within 30 km of a mithril or adamantine deposit mines it (finite), sells it to rich towns
  and the find goes in the chronicle.

## Trade (yearly)

Network: every market place links by land to its 6 nearest markets within 250 km (cost = km × wagon terrain cost ×
1.25 for winding × road factor), ports to ports within 800 km by sea (km ÷ 6 + 20), river ports within 250 km by
river. Each market, in id order, finds the cheapest routes to all others (Dijkstra) and buys what its area lacks
from the nearest markets with spare, up to each good's carrying range; carriage eats up to half the value at the
edge of the range. The value moved is credited to both ends and to every stretch of the route.

Work from trade: a merchant or carter household per ~3,000 d handled a year at a market, and a making household
(miners, salt boilers, weavers) per ~2,000 d exported. These become job slots, so trading and exporting towns grow.

## Roads

Traffic (d a year, smoothed) upgrades a land link when held for 3 years: **path → track** at 1,500 d, **→ road**
at 15,000 d, **→ paved** at 150,000 d (only with a town at one end and stone in reach). Road factor on cost: path
1.0, track 0.75, road 0.55, paved 0.45. A stretch whose traffic stays under a fifth of its level for 20 years falls
back one grade. Routes are traced on the 16 km grid by A* over wagon terrain cost, so roads follow valleys and
passes. The map draws paths faintly and tracks, roads and paved roads in stronger colours (Layers → Roads).

**Village lanes** (`UpdateLanes`, yearly and at Year 1): every village and hamlet keeps a lane to the market it
attends, or, with no market, to its nearest bigger neighbour within 25 km, so the lanes form trees with no loops. A
lane from a village of 60+ households to its market is worn into a cart track. Year 3: ~2,400 lanes, average 12 km.
Lanes are drawn only when villages show (camera under ~250 km); the market-to-market routes show from further out.

## First calibration (headless, 150 years)

300 paths, 14 tracks and 3 roads, 79 sea and river lanes; the busiest market handles ~43,000 d a year with ~40
households living by it. Unmet needs raise deaths slightly (crude death rate ~33–34 ‰ against ~31–32 ‰ before).

## Next

Prices and real stocks (`resources.md` §7), craft recipes in towns (wool → cloth, ore → iron), transit trade at hubs,
fairs drawing traders from further, starmetal falls, and travel times on the ruler using roads.
