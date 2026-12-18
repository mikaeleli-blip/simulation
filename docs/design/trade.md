# Resources, prices, long-distance trade and roads (first slice, Dec 2026)

Owner's direction: resources sit where they occur, what a village, town or city can reach must matter, trade needs
roads, and the settlements build those roads among themselves; then: prices that rise and fall with supply and
demand. This is the first working version; craft recipes and money (`currency.md`) come later in the economy milestone.

## Where resources are (`Core/Economy/ResourceMap.cs`, 16 km grid)

| Good | Where | Need (per household a year) | Carried overland (water ×6) |
|---|---|---|---|
| salt | warm dry coasts (sun-dried pans), cool coasts (boiled), salt flats, brine springs / rock salt in patches inland | 1 unit (≈ 35 kg) | 600 km |
| iron | ore bodies in patches of hilly country; bog iron in wetland and northern forest; ironstone in patches of lowland | 1 (tools, plough irons) | 600 km |
| timber | forests (less in scrub, savanna, grassland) | 1 (firewood, repairs) | 40 km |
| stone | hills and mountains; field stone everywhere a little | building only | 30 km |
| cloth (wool) | open grazing land | 1 (+0.5 per non-farming household) | 1,500 km |
| fish | sea coasts, lakes, big rivers | towns: 0.6 per non-farming household | 250 km |
| horses, furs, wine, silver | steppe and cool grassland; boreal forest and tundra; Mediterranean and warm dry lands; patches in high mountains | burghers' luxuries | 800–5,000 km |
| mithril, adamantine, ironwood | 3–8 and 5–10 finite deposits in the highest ranges / mountain belts; old-growth rain and subtropical forest | rich towns | worldwide |

A place reaches everything within a day's walk (22 km). A household with full access makes a few units a year
part-time (salt 6, iron 3, timber 3, cloth 1.6, …), more when the good sells dear (see Prices). A market pools what its
villages make and need; a village with no market within half a day trades through the nearest market within ~5 days
(pedlars).

## What access does

- **Iron:** harvests × (0.93 + 0.07 × iron met): tools and ploughshares.
- **Salt:** food spoilage × (1 + 0.6 × salt missing).
- **Warmth:** firewood (straw, dung and peat stand in for at least 60 %) and cloth (homespun covers at least 50 %)
  set the cold part of winter mortality (`population.md` §3.2 `FuelSufficiency`).
- **Stone and timber:** walls and great temples cost up to 60 % more without stone in reach; temples, palisades and
  harbours likewise without timber.
- **Rushes:** a settlement within 30 km of a mithril or adamantine deposit mines it (finite), sells it to rich towns
  and the find goes in the chronicle.

## Prices: supply and demand

Prices are reckoned in pennies (d) of silver as a yardstick (there is no money in the simulation yet; `currency.md`
will later make the money stock part of the price level). Every market has its own prices.

**Grain, monthly** (`SettlementSim.Markets.cs` `MarketBuy`). Supply is what the attending villages can spare — their
store above their own needs to two months past the next harvest — of which they bring half (a quarter from other
markets' villages that a big town also draws on), less what is lost on the road. Demand is what the market's
non-farming households need over the same stretch, plus a top-up when the place's own store is short. The price
clears the two with Gregory King's elasticities (demand 0.3, farmers' sales 0.1): price ∝ (wanted ÷ offered)^2.5, so a
tenth short is ~+30 %, a third short ~×2.7, half short ~×5.7; bounds ×0.5–×8 of the usual 0.3 d a kg. **Dear grain
draws out the reserve:** villages keep two months past harvest back, but from ×1.2 upward they part with some of the
grain between their own need to harvest and that reserve (none at ×1.2, all of it by ×4), and the price is solved
(bisection) with that margin on the supply side. Without it a market whose villages held only their reserve before
harvest saw no grain offered and sat at the ×8 cap; now ×4+ months come only in real bad years. The price moves
40 % of the way to that level each month, so it climbs through a hungry spring and falls after a good harvest. At the
price, townsfolk buy less (×price^−0.3) and farmers sell a little more of their store (×price^0.1; below the usual
price they hold back, ×price). What is bought is what the townsfolk eat: dear bread means hunger in town even where
grain exists. Grain at 3× or more in a town makes the chronicle ("Bread is dear in …"), at most once a decade per town.

**Goods, yearly** (`SettlementSim.Trade.cs` `TradeYear`). Each market has on hand this year's making plus what its
merchants kept from last year. The clearing price for good g is

  price = usual × ((1 + ¼) × need ÷ on hand)^(1 ÷ Ed)  (bounds ×0.25–×6; ×0.25 where nobody buys it)

— the ¼ is the quarter-year's stock merchants like to hold. Demand elasticity Ed: salt 0.3, iron 0.4, timber 0.5,
stone 0.7, cloth 0.6, fish 0.8, horses 1.0, furs 1.2, wine 1.2, silver 1.0, mithril and adamantine 0.8, ironwood 1.0.

- **Merchants** carry goods from cheap markets to dear ones (cheapest delivered source first) while the dear price
  still beats the cheap one plus carriage plus a tenth: each load is sized (bisection) so that afterwards the dear
  price ≈ cheap price ÷ share arriving × 1.1. Buying raises the price at the source, selling lowers it at the
  destination. The share arriving is half at the good's range and a quarter at twice it (exp(−0.69 × cost ÷ range));
  past 3.6× the range under 8 % would arrive and nobody bothers. So the further from the salt pans, the dearer the salt.
- **Demand response:** at the year's price people use need × (price ÷ usual)^−Ed, never more than is on hand. The
  share of needs met (salt, iron, timber, cloth) drives the effects under *What access does*: dear salt means more
  spoiled food even where salt can be bought.
- **Stocks:** what is left is kept for next year, less decay (fish 50 %, wine 30 %, horses and furs 15 %, timber and
  cloth 10 %, salt 5 %, iron 3 %, stone and metals 0), up to a year's need (or half a year's making).
- **Supply response:** next year each village makes (price ÷ usual)^Es as much (0.3–2.5): Es salt 0.6, iron 0.5,
  timber and stone 0.8, cloth and fish 0.6, furs 0.5, wine 0.4, horses, silver and ironwood 0.3, finite lodes 0.
- **Stickiness:** the year's price is half last year's and half the new clearing price.

So a shortage raises the price, which draws goods in from further away, cuts use, and makes more people take up the
work the next year; a glut lowers it, sends goods out to dearer markets and makes fewer bother. Prices show when
hovering a market or village (grain in d a kg; goods in d for a household's year of it; × the usual price, orange
dear, green cheap; "none to be had" for a need nobody can supply).

## Trade (yearly)

Network: every market place links by land to its 6 nearest markets within 250 km, and one with fewer than 2 of those
keeps caravan routes to its 2 nearest within 600 km (cost = km × wagon terrain cost × 1.25 for winding × road
factor); ports link to ports within 800 km by sea (km ÷ 6 + 20), river ports within 250 km by river. Each market, in
id order, finds the cheapest routes to all others (Dijkstra) and the merchants trade as above. The value moved (at
the source price) is credited to both ends and to every stretch of the route.

Work from trade: a merchant or carter household per ~3,000 d handled a year at a market, and a making household
(miners, salt boilers, weavers) per ~2,000 d exported. These become job slots, so trading and exporting towns grow —
and dear goods make more of both.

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

Trade and roads (before prices): 300 paths, 14 tracks and 3 roads, 79 sea and river lanes; the busiest market handled
~43,000 d a year with ~40 households living by it.

With prices (Dec 17, 2026), Year 150, 682k people (unchanged), 114 markets, 20 towns:
- Salt: the world now makes about what it needs (123k units against 124k) and uses 85 % of its need; median market
  price ×2.1 of the usual (quarter of markets under ×1.3, a quarter over ×5 — the salt-poor inland heartlands until
  the network reaches them). The demand-weighted salt price falls from ×3.0 in the first decades to ×2.3 by Year 150 as
  markets multiply and link up.
- Iron: median ×1.3, demand-weighted ×1.9–2.0; a few hill-less regions stay short.
- Grain: the townsfolk-weighted price swings ×0.8–1.05 year to year; most farm-country markets sit at the ×0.5 floor
  (land-rich villages hold big stores); towns in bad years reach ×3–8 and make the chronicle.
- Cloth ×0.8 (a slight glut), timber ×0.6, fish and horses at the floor away from towns; wine, silver and furs ×6 in
  towns far from where they are made.
- Trade handled ~1.2 M d in Year 150; 260 paths, 71 tracks, 29 roads, 94 water lanes.

## Since then (cities, Dec 18, 2026)

- **Grain reach.** A town buys grain from as far as the price pays for the cartage: 10 + (1 − 1/price) / 0.33 % km
  (×1.5 → ~110 km, ×2 → ~160 km, at most 200 km overland, twice that for a port or river town, at most 300). Its own
  reach as it grows is 17.5 km + pop/200. So dear bread draws grain from further, and the price settles where the
  cartage of the last load meets it (von Thünen). `SupplyKm` in `SettlementSim.Cities.cs`.
- **Transit trade.** Every market a trade route passes through is credited half the value moved, for its carters, inns
  and dealers. These become trade jobs like the rest.

## Next

Grain carried market to market by merchants (stocks, by water first), money and the price level (`currency.md`), craft
recipes in towns (wool → cloth, ore → iron), fairs drawing traders from further, starmetal falls, and travel times on
the ruler using roads.
