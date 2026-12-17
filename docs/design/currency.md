# Currency: how people pay, reckon and store wealth

Design document. Status: draft (Dec 2026). Owner of: the kinds of money (gift, barter, commodity money, weighed
metal, coins, credit), how each appears, spreads and decays, who issues coins and what they look like, exchange
between monies, money stocks and flows. **Not** owned here: prices and markets as such (the economy milestone,
M3), where silver and copper are found (map task), taxes and state finance (politics, M4) — this document gives
them hooks.

Shared rules: `README.md` (owner decisions: pure fantasy, every people unique, realistic pace, medieval forever).
Units: grams of fine silver (g Ag) for metal money; `resources.md` reference pennies (d, ≈ 1.33 g Ag each) as the
designers' yardstick only — **no real currency names ever appear in the game**.

---

## 0. Summary in plain words

- **Money is not one thing.** Real pre-modern peoples used several kinds of money side by side: obligations and
  gifts between kin, customary equivalences ("a cow is worth six sheep"), a common good as the yardstick
  (cattle, cloth, salt, grain), metal weighed on scales, coins struck by someone people trust, and above all
  **credit** — debts remembered, notched on tallies or written down. The game models all of them.
- **Day one (Year 1):** every people reckons wealth in **its own standard good**, chosen from its land and
  culture: herders count in cattle or horses, oasis farmers in grain measures, weavers in lengths of cloth, salt
  traders in salt cakes. Fines, bride-wealth and blood-price are set in it. Silver exists only as ornament.
  Most exchange is gift, barter and neighbourly credit.
- **Then money climbs a ladder, unevenly.** Where silver (or copper) flows through a busy market, people start
  **weighing metal** on scales against their own weight standard. Decades later, where a trusted issuer exists
  — a temple, a town council, a strong chief — someone **strikes coins**. Coins spread along trade and
  contact, foreign coins circulate before local ones, and every issuer's coins are its own: own name, weight,
  metal, shape and pictures, all generated from its culture and language. Villages stay mostly on kind and
  credit for centuries; towns and cities monetise first.
- **Credit is everywhere from the start** (neighbours owe each other), grows into written bonds where people
  write, and into transferable merchant bills between distant cities with fairs. Faiths that forbid interest
  push credit into other forms; peoples with a debt-release year lend less as it approaches.
- **Money can go backwards:** issuers short of silver or at war **debase** coins (less silver per coin); good
  coins disappear into hoards, prices (later) rise and trust falls. War and raids make people bury silver;
  plague leaves more coin per survivor; trade deficits drain metal away and markets fall back on cloth or grain.
- **What it changes now** (before the economy milestone): how easily villages sell surplus at market, whether
  labourers, rents and tithes are paid in kind or coin, where wealth accumulates (hoards, temple treasuries — and
  what raiders carry off), culture (trade booms, republics), and a strong identity layer: each people's money
  looks and sounds like them. **In M3** the money stock and its kinds feed prices.
- **Cheap:** ~14 bytes per settlement, a small table per market area and per coin type, yearly updates riding on
  the existing market and culture passes.

---

## 1. The kinds of money

Money has three jobs, and different things can do each job in the same place at the same time:
**unit of account** (what values are reckoned in), **means of payment** (what actually changes hands),
**store of value** (what wealth is kept in). A people may reckon in cows, pay in grain and keep its wealth in
silver arm-rings. The model keeps the three apart.

| Kind | What it is | Real-world mechanism (research only) | Needs |
|---|---|---|---|
| **Gift and obligation** | goods given now against a loose future return; chiefs and temples gather and redistribute | reciprocity and redistribution in kin-based societies ([Mauss], [Polanyi]) | nothing — always present |
| **Customary equivalences** | fixed ratios between goods ("1 ox = 2 cows = 12 sheep"), set by custom or assembly, used for fines, bride-wealth, compensation | cattle and cloth standards in early law codes; Iceland set a cow-value and ratios at assemblies ([Kúgildi]) | a culture |
| **Commodity money** | one widely held good is the yardstick and often the payment: cattle, horses, grain measures, standard cloth, salt cakes, iron bars, furs, dried fish, shell or bead strings | standardised legal cloth as Iceland's main currency for centuries ([Vaðmál]) | the good is common, durable, divisible, valued |
| **Weighed metal** | silver (or copper, gold) of any form — ingots, rings, cut pieces — valued by weight on scales against standard weights; pieces nicked to test purity | the Viking-age bullion economy with standard weights and hacksilver, side by side with coin users ([Kershaw], [Hacksilver]) | metal inflow, scales and weights, trade |
| **Coins** | metal pieces of guaranteed weight and fineness, marked by an issuer; counted, not weighed | struck coinage with mint charges (seigniorage, brassage) ([Munro]) | an issuer people trust, metal, a market |
| **Credit** | debts: remembered, tallied, written; later transferable notes between merchants at distant places | village debt networks touched up to ~⅔ of households a year in 14th-c. England ([Briggs]); bills of exchange from 13th-c. Italian merchants, settled at fairs ([Champagne], [Bills]) | trust; for writing: scribes; for bills: cities, fairs, law |

**Money of account** is the name of the reckoning unit and its multiples ("big unit = 20 middle = 240 small").
Real systems often had units of account that were no coin at all. Each culture and each coin issuer has its own.

---

## 2. The monetary stage of a place

Each **market area** (a market town and its linked villages, `settlements.md` §5.1) has a **stage** — the most
advanced kind in common use — and a **monetisation** level: the share of exchange value settled in metal or
coin rather than kind or credit.

| Stage | Name | What people do | Typical monetisation |
|---|---|---|---|
| 0 | `Kin` | gift, obligation, barter by customary ratios, neighbourly credit | 0 |
| 1 | `Commodity` | stage 0 + a standard good reckoned and often paid (every Year-1 people) | 0 (metal) |
| 2 | `Weighed` | stage 1 + silver/copper weighed on scales at the market | 0.05–0.3 |
| 3 | `Coined` | stage 2 + coins (own or foreign) are the usual market payment | 0.2–0.6 |
| 4 | `Credit` | stage 3 + written bonds and transferable merchant notes; deposits with temples or money changers | 0.4–0.8 |

Villages without a market are stage 1 (their culture's standard). A settlement's **effective** stage is its
market area's, lowered one step if it is more than ½ day from the market town (`settlements.md` market links).
Nomad clans are stage 1 (herd standard) unless they hold coin from trade or raids (then 2, using coin as weighed
metal — a very common real pattern: foreign coins treated as silver by weight or worn as ornament).

### 2.1 Effects of the stage (before M3 replaces them with prices)

| Effect | Stage 0 | 1 | 2 | 3 | 4 | Read by |
|---|---|---|---|---|---|---|
| `ExchangeFriction` (× on `SellShare`) | 0.70 | 0.80 | 0.90 | 1.00 | 1.05 | `settlements.md` §5.3 market exchange |
| Market reach (× effective hinterland radius) | 0.8 | 0.9 | 1.0 | 1.05 | 1.1 | `settlements.md` centrality |
| Wage paid in coin (labourers) | 0 | 0 | 0.2 | 0.5 | 0.7 | `settlements.md` occupations |
| Rent, tithe, tribute paid in coin | 0 | 0 | 0.1 | 0.4 | 0.6 | `religion.md` tithe, politics |
| Craft threshold (× households needed) | 1.2 | 1.1 | 1.0 | 0.9 | 0.85 | `settlements.md` §5.3 crafts |

Design numbers, tunable; the direction is the point: money lowers the cost of trading with strangers, so towns
grow larger hinterlands and support more crafts. Within a village, kind and credit work almost as well as coin,
so stage matters little there.

---

## 3. Day one: each people's standard good

At Year 1 every culture (`culture.md`, ~100–150 of them) gets a **standard good** (`UnitGood`) and a table of
**customary equivalences**. Nomad clans' cultures too.

### 3.1 Choosing the standard good

Candidates are `resources.md` ids (or herd units). Score for each culture:

`score = Availability × Durability × Divisibility × Portability × ThemeWeight × Taboo × chance(0.7–1.3)`

| Candidate | Availability (from the hearth's land) | Durability / divisibility / portability | Theme and custom weights |
|---|---|---|---|
| `cattle` (cow-units) | herding share, grassland | high / low / walks | `Herd` ×3, bride-wealth in cattle ×2 |
| `horse` | steppe, nomads | high / low / walks | `Horse` ×4 |
| `sheep` (sheep-units) | dry pasture, nomads | high / medium / walks | `Flock` ×3 |
| grain measure (`wheat`, `barley`, `millet`, `rice`) | arable share | medium (spoils) / high / bulky | `Grain`, `Wells` ×2; communal granary ×2 |
| standard cloth (`wool_cloth`, `linen`) | weaving speciality, sheep | high / high / good | patterned weaving ×3; women's council ×1.3 |
| `salt` (cakes or bars) | salt works, salt flats, sea | high / high / good | `Salt` ×4 |
| `iron` bars | bog or rock iron, smiths | high / medium / heavy | `Forge` ×3 |
| `furs` | boreal hunters | medium / medium / good | `Hunt` ×2 |
| `salt_fish` | cold coasts | medium / high / good | `Sea` ×1.5 |
| shell or bead strings | warm coasts | high / high / good | `Display` +, `Sea` ×1.5 |
| `honey`/`wax` cakes, `oil` jars | forests, olive land | medium / medium / medium | rare picks, add variety |

`Taboo` = 0 if the culture's taboos forbid the good (a sacred animal, "no iron in rites" for iron). The
anti-repetition rule of `culture.md` applies lightly: if a neighbour of the same culture family already uses
the same standard, the score of the top candidate is ×0.8, so sister peoples often but not always share it.

Some peoples get **two** standards (35 %): a big one for land, bride-wealth and fines (cattle, horses, cloth)
and a small one for daily exchange (grain, salt, eggs-and-hens counted in grain). That is the commonest real
pattern and gives texture.

### 3.2 Customary equivalences

Each culture stores ratios between its standard and ~8 common goods (other animals, grain, cloth, iron, salt,
a day's labour): `ratio = refValue(a)/refValue(b) × (1 ± 0.25 culture noise)`, fixed at birth. They are **sticky**
(custom, not price): each decade they move 5 % of the way toward what the market area's actual exchange implies
(in M3: toward prices). So two peoples may disagree on what a horse is worth — trade between them carries a
"haggling" friction of `0.03 × |log(ratioA/ratioB)|` until contact evens them out.

**Uses that read them now:** bride-wealth (`culture.md` marriage customs), blood-price and fines (law customs),
temple offerings, founding parties' kit valuation (cosmetic), and the inspector ("a good horse is worth 9 cows
here").

---

## 4. Weighed metal

### 4.1 When it appears

A market area moves from stage 1 to 2 when, for 10 consecutive years:

- silver (or copper) passes through it: ≥ 3 kg Ag/yr, from mines in its hinterland (`resources.md`
  `smelt_lead` / silver refining output), from trade with a stage ≥ 2 area, or as plunder; **and**
- the market town has existed ≥ 20 years; **and**
- the main culture's `Commerce` > −0.3 (deeply anti-commercial peoples keep metal as ornament and gift).

Copper-only regions (copper ore, no silver) use copper by weight, valued ~1/60–1/100 of silver.

### 4.2 Weight standard

On adoption the culture defines a **weight standard**: a base unit of 4–30 g (seeded), and multiples on its
counting base (§6.2), e.g. base unit × 10, × 60. Sister cultures inherit and drift it (±5 % at a split), so
related peoples' weights are close but not equal — a real-world pattern that makes weights an archaeological
signature, and in-game a tell of shared ancestry. Scales and weights become a craft output (`metalwork`).

### 4.3 Practice

Silver circulates as ingots, rings and cut pieces; people nick or bend pieces to test purity (fineness is
uncertain: weighed silver trades at a 2–5 % discount for testing). Arm-rings and neck-rings double as wealth on
the body (`Display`). A share of weighed silver is always held as ornament (40 % at stage 2, falling later).

---

## 5. Coins

### 5.1 The first coin

The culture innovation `coin and weights` (`culture.md` pool U, §3.6) gives the *idea*. A market area actually
**strikes** coins when all hold:

1. stage 2 for ≥ 30 years (so first coins appear a generation or more after weighed silver), and the market
   has existed ≥ 50 years (`culture.md`'s prerequisite);
2. a metal supply of ≥ 5 kg Ag/yr (or ≥ 300 kg copper/yr for copper coin);
3. an **issuer**: someone people trust to guarantee weight and purity. Before politics: an **organised temple**
   (`religion.md`, a temple with priests and treasury), a **town council** (`settlements.md` §5.5), or a
   **strong chief/headman** of a Town (a notable with `Prestige`). After M4: lords, kings, republics, city
   leagues, theocracies.

Then each year `p = 0.03 × (1 + 0.5·Commerce) × (1 + 0.3·Learning) × (1 + 0.3·Display) × IssuerTrust`.
Elsewhere, **foreign coins** arrive first through trade and are used by weight or tale (counted); an area that
already holds ≥ 20 % foreign coin has `p × 2` and its first coins **imitate** the dominant foreign coin's weight
and look (later drifting to its own style) — a very common real path.

### 5.2 A coin type

Each issuer's coinage is a **coin type** (`CoinType`), generated once and then changed only by events
(recoinage, debasement, new denominations):

| Field | Generated from |
|---|---|
| Metal | silver (default), copper/bronze where silver is scarce, gold only in a City with ≥ 2 long-distance trade links and gold inflow (late, rare) |
| Weight, fineness | weight 0.5–8 g (silver; heavier for copper), often a fraction of the culture's weight unit; fineness 800–970 ‰ for silver at first |
| Denominations | 1 at first; a second (half or double, or a big "trade coin") after ~50 years of coinage in a Town with ≥ 5,000 people |
| Money of account | the culture's counting base gives the multiples (§6.2) |
| Shape | struck round disc (65 %), cast disc with a hole (copper, 10 %), square or many-sided (10 %), stamped bar or ingot (10 %), stamped ring (5 %); weighted by culture style and `Tradition` (keeps the weighed-metal forms longer) |
| Pictures | obverse: the issuer's emblem — banner charge, theme symbol (a well, a horse, salt crystals), a deity's emblem (`religion.md`), or a ruler's head (needs `Hierarchy` > 0.3 and `Display` > 0.2); reverse: geometric pattern (rays, knots, grid, rosette, wave) or a second emblem; inscription in the culture's script if it writes (`Learning`, scribal tradition) |
| Edge, size | plain or beaded rim; thin-wide vs thick-small (style seed) |
| Name | from `language.md`: the issuer's weight word, "piece", "ring" or "silver", the picture ("the horse"), the issuer's name, or a deity; plus a nickname people give it from its picture (§6.1) |

**Mint charges:** the issuer keeps `seigniorage + brassage` from metal brought to be struck: 2–6 % in
sound-money places (design default 4 %), rising to 10–30 % in debasement episodes (design numbers) — late-medieval princes
took a seigniorage on every mint run and pushed it up mainly to pay for war ([Munro], [Munro2]).

### 5.3 How coins move

- **Minting**: metal reaching the issuer's market (mines, trade, tribute, plunder) is struck at a rate set by
  the mint price: if the issuer pays well for bullion (low charge), metal flows in.
- **Circulation**: monthly market exchange (`settlements.md` §5.3) pays a share of each sale in coin (= the
  area's monetisation), so coin diffuses from towns into villages that sell food. Rents, tithes and (later)
  taxes pull it back to temples, lords and towns.
- **Wear and loss** (design estimates): coins lose ~0.2 % of weight a year in use; ~0.3 %/yr of the stock is
  lost (dropped, buried and never recovered — hoards of people killed in raids, plague or war are the big part).
- **Hoarding**: insecurity (raids in the last 10 years, war, famine) raises the hoarded share from ~20 % to up to
  60 %; hoarded coin does not circulate, so monetisation falls in bad times and recovers in peace.
- **Drain**: luxury imports and tribute paid out move metal away; areas with a lasting deficit lose coin and
  slide back a stage (see §8).

### 5.4 Exchange between coins

Where several coin types meet (border towns, fairs, ports), **money changers** appear (a Town occupation once
≥ 2 coin types each hold ≥ 10 % of circulation). Rates between coins:

`rate(A→B) = fineContent(A)/fineContent(B) × trust(A)/trust(B)`, minus a changing fee of 1–3 %.

`trust` (0.85–1.05) rises with years of unchanged standard and the issuer's prestige, falls after each
debasement. One coin of high trust and wide trade becomes a **trade coin**: accepted far outside its issuer's
lands, imitated by others, and a source of prestige for its issuer (`culture.md` `Prestige` +). Where good and
bad coins circulate at the same face value, the good ones are hoarded, melted or exported and the bad ones
remain (Gresham's law): the model moves the heavier types' share into hoards when face values are equal.

---

## 6. Names, counting and the look of money

### 6.1 Names

All names come from `language.md` (pure fantasy, filtered). New lexicon concepts needed: **weight, piece, ring,
silver, copper, share, measure, debt, count, price** (added to `language.md` §2.4 by this document). Naming
rules:

- **Standard good** (stage 1): the culture's own word for it, often a compound with "good" or "full"
  ("full-cow", "law-cloth") — a 1–2 word unit name.
- **Weight units**: the word for weight or a body/seed measure, with multiples as compounds or loan-numbers.
- **Coins**: 40 % issuer-based ("the [town]-piece"), 30 % picture nickname ("horses", "wells"), 20 % weight
  word, 10 % deity or ruler name. People in other cultures call it by their own exonym for the issuer plus
  their word for piece, so one coin has several names on its card.
- **Money of account**: big/middle/small unit names; the small unit is usually the first coin's name.

### 6.2 Counting base

Each culture has a **counting base** used for its weights and money of account: 10 (40 %), 12 (25 %),
20 (20 %), 60 or 6 × 10 (10 % — weighted up by star or moon reckoning customs), 8 (5 %). Sister cultures
usually keep their parent's base. Money of account multiples follow it, e.g. base 12: small × 12 = middle,
middle × 20 = big; base 10: × 10, × 10. The inspector writes sums in the local system
("3 big, 4 middle, 7 small"), with the silver weight on hover.

### 6.3 The look

The renderer needs a `CoinStyle` record per coin type (shape, metal colour, rim, obverse motif id, reverse
pattern id, inscription glyph seed, wear level) to draw small coin icons on culture and (later) polity cards
and in a coin card. Motifs reuse the culture's banner charges and the faith's emblems, so a people's money
visibly belongs to it; daughter cultures' coins keep the parent's layout with a changed emblem, like their
banners.

---

## 7. Credit

Credit is the biggest form of "money" in any medieval village and the model treats it as such.

| Form | When | Mechanism in the model |
|---|---|---|
| **Neighbourly credit** | always | within a settlement: lending grain and seed in the hungry months, repaid at harvest. Shifts food between households (smooths `population.md` hunger by ~5–10 % of a bad year's shortfall at no extra food); `CreditNet` per settlement tracks village-to-village and village-to-town debts |
| **Tallies** | stage ≥ 1 | notched sticks or cords; no writing needed; extends credit to the market town (villages buy iron, salt on credit against the harvest) |
| **Written bonds** | scribal tradition or written law | debts recorded and enforceable by a council or temple court; credit volume ×1.5, default losses −30 % |
| **Temple and money-changer deposits** | stage ≥ 3, an organised temple or money changers | wealth stored safely (temple treasuries are also plunder targets, `religion.md`); deposits lent out where the faith allows |
| **Merchant notes (bills)** | stage 4: ≥ 2 Cities linked by long-distance trade, the `fair circuit` innovation, written law | a merchant pays at one city and is repaid at another without moving metal; settled at fairs; multiplies the effective money stock in the linked cities by 1.2–1.5 and lowers the drain of metal between them |

**Interest and faith.** A faith with *no lending at interest* (`religion.md` CustomRules, `culture.md` taboo
pool R) bans interest for adherents: lending among them falls to ×0.5, and substitutes appear (shared-profit
partnerships, rent-charges on land, lenders of another faith or culture as a minority occupation — a source of
both prosperity and friction, a hook for `religion.md` persecution events). **Debt release** customs (`culture.md`
"year of renewal", every N years) lower lending in the last third of the cycle (×0.6) and wipe village debts
at the release (`CreditNet` → 0, a small burst in `Collective`).

**Default and debt-bondage.** After two failed harvests, a share of village debt defaults; where the culture
allows *debt-bondage* (`culture.md` pool U), defaulting households become bonded labour of the creditor's
settlement (population moves as a culture-tagged migrant flow) — dark, realistic, and on per the owner's
decision.

---

## 8. Crises and going backwards

| Crisis | Trigger | What happens |
|---|---|---|
| **Debasement** | issuer under strain: after M4, war or debt (politics decides); before M4, a temple or council after a famine or raid with an empty treasury (p = 0.05/yr per crisis year) | fineness −10…−40 %; issuer gains the difference on recoined metal; `trust` −0.05…−0.15; good old coins hoarded/exported (§5.4); in M3, prices rise but **less than** the debasement in the short run (late-medieval evidence, [Munro2]) |
| **Recoinage** | after a debasement, a new issuer, or ≥ 100 years of wear | all coin called in and restruck to a new standard; costs the holders the mint charge; trust +0.05 if the new standard is honest |
| **Coin famine** | metal drain (deficit, tribute paid out), mines exhausted, hoarding | monetisation falls; if < 0.1 for 20 years the area drops a stage and falls back on its standard good and credit (the culture's standard comes back into use — it never vanished) |
| **Plague** | `population.md` pestilence | the same coin with fewer people: coin per head up; wages paid more in coin; credit networks strained but resilient ([Briggs]) |
| **Counterfeiting and clipping** | coin with trust > 0.9 and lax issuer (no council/temple court) | 0–3 % of stock false or clipped; lowers trust slowly; a written-law culture punishes it (lowers rate) |
| **Plunder** | raids and sacks (`founding.md` §8.4 raids, later war) | coin, hoards and temple treasure move to the raiders; nomad clans gain stage-2 metal (often worn as ornament) |

---

## 9. Calibration and pace

- **Year 1:** all ~100–150 peoples at stage 1 (standard goods); no weighed metal markets; silver as ornament.
- **First weighed-metal markets:** Year ~40–120, in the earliest towns near silver (mines or a coast with trade).
- **First coins:** Year ~120–300, after a town has had weighed metal ≥ 30 years and a temple or council emerges.
  The world's first few coinages are scattered and unrelated (independent invention is allowed, p as in §5.1,
  but spread from a neighbour is ~10× likelier once coin exists within contact).
- **Towns mostly coined:** Year ~300–500 in the busiest regions; remote and anti-commercial peoples much later.
- **Merchant notes:** only after Cities with fairs and long-distance trade exist (from Year ~350–600).
- **Money stock targets** (for M3 and tuning; order-of-magnitude, real-world yardsticks): a mature, heavily
  monetised medieval kingdom held perhaps ~1–2 million pounds of coin for ~5–6 million people around 1300, i.e.
  roughly 50–100 d (≈ 70–140 g Ag) per head ([Allen], [Mayhew]); early coin-using regions a few d per head;
  villages far from markets far less. Target per head by stage: 0–1: 0; 2: 1–10 g Ag; 3: 10–80 g;
  4: 50–150 g (+ credit).

---

## 10. Three peoples, three monies (worked example)

Using `culture.md`'s worked examples (names from `language.md`: the Linelre, the Sozonyu, the Thakufu).

- **The Linelre** (oasis wells, collective, strict, debt release every 9th year): standard good = **grain
  measures** (communal granary custom), with water-shares of the wells reckoned in grain. Weighed silver comes
  late (low `Commerce`); their first coins, around Year 260, are struck by the well-temple: square, copper and
  silver, a well on one side and a grid on the other, counted in base 12. Lending is low before each release
  year; the temple's grain store is their bank.
- **The Sozonyu** (salt traders, oaths, commerce): standard = **salt cakes**; they weigh silver by Year 60 at
  their salt market with a 9 g weight unit (their sister people use 8.6 g). Their council strikes round silver
  pieces nicknamed for the salt crystal on them by Year 150; by Year 300 these are a **trade coin** used across
  three cultures, each calling it by its own name. Oaths sworn on coin make written bonds unnecessary for a
  century; a debasement after a long war in Year 410 costs them their trade coin's place.
- **The Thakufu** (horse clan): standard = **horses**, small sums in sheep; bride-wealth in horses. They never
  coin; they take Sozonyu pieces in trade and raids, weigh them, and wear them as neck-rings. When part of the
  clan settles (Year 330), the new village keeps reckoning in horses for two generations before its market
  town's coin takes over daily use.

Same mechanism, three different monetary lives — and none of them is a template.

---

## 11. Data and cost

```csharp
public enum MoneyStage : byte { Kin, Commodity, Weighed, Coined, Credit }

// per culture (culture side table; ~3,000 over a long game)
public struct CultureMoney {
    public ushort UnitGood, SmallGood;          // resource ids or herd units; SmallGood 0 = none
    public byte CountingBase;                   // 6, 8, 10, 12, 20, 60
    public float WeightUnitG;                   // 0 until weighed metal adopted
    public byte[] EquivRatioQ;                  // ~8 customary ratios, log-quantised
    public ushort UnitNameId, WeightNameId;     // language.md name ids
}

// per coin type (~1,000–5,000 over a long game)
public sealed class CoinType {
    public ushort Id, IssuerSettlement, IssuerFaith; public int IssuerPolity;   // one of these set
    public byte Metal;                          // Ag, Cu, Au
    public float WeightG; public short FinenessPerMille; public byte Denoms;
    public float Trust;                         // 0.85..1.05
    public float MintedKgAg, InCirculationKgAg;
    public ushort NameId; public ushort[] ExonymIds;
    public CoinStyle Style;                     // shape, metal colour, rim, motifs, glyph seed
    public short FirstYear, LastYear; public ushort ImitatesCoin;
}

// per market area (≤ ~20,000)
public struct MarketMoney {
    public MoneyStage Stage; public byte Monetisation;      // 0..255 → 0..1
    public ushort Coin1, Coin2, Coin3; public byte Share1, Share2, Share3;   // circulating mix
    public float StockKgAg, HoardShare, MetalFlowKgYr;
    public short YearsAtStage;
}

// per settlement (~14 bytes; side table aligned with the settlement store)
public struct SettlementMoney {
    public float MoneyStockGAg;                 // coin + weighed silver held (incl. hoards)
    public float CreditNet;                     // owed to (+) / owing (−), in silver-equivalent grams
    public ushort MainCoin;                     // 0 = none
    public byte HoardShare, ForeignShare;
}
```

| Pass | Cadence | Cost (200,000 settlements, ~10–20k market areas) |
|---|---|---|
| Coin share of market payments, credit at harvest | monthly, inside `settlements.md` market exchange | a few multiply-adds per link: negligible |
| Stage checks, minting, wear and loss, hoarding, exchange shares, trust | yearly per market area | ~20k × ~50 ops: < 1 ms |
| Customary ratio drift, counting/weight inheritance at culture splits | decadal, inside `culture.md`'s pass | negligible |
| Memory | — | settlements ~2.8 MB; market areas ~0.6 MB; coin types < 1 MB |

The money layer adds < 5 MB and well under 1 % CPU to the reviewed budget (`review.md` §P2.3).

---

## 12. Display

- **Money map layer** (O cycle, after the culture and faith layers): colour by stage; hatching by the dominant
  coin type's issuer colour where coined.
- **Inspector line:** "Reckons in horses; pays in grain and salt; Sozonyu pieces 30 % of market payments."
- **Coin card** (from the culture or settlement card): drawn coin icon, names in each culture that uses it,
  issuer, metal, weight and fineness, first year, debasement history, where it circulates.
- **Chronicle events:** first weighed-silver market, first coinage, a coin becoming a trade coin, debasements,
  recoinages, coin famines, great hoards lost in a sack.

---

## 13. Interfaces

**Provides**

| Call / data | Used by |
|---|---|
| `Stage(s)`, `Monetisation(s)`, `ExchangeFriction(s)` (× `SellShare`), `MarketReachMult(s)`, `CraftThresholdMult(s)` | `settlements.md` §5.1, §5.3 |
| `PayInCoinShare(s, PaymentKind)` (wage, rent, tithe, tribute) | `settlements.md` occupations, `religion.md` tithe, politics |
| `UnitGood(culture)`, `CustomaryValue(culture, resA, resB)`, `FormatSum(culture, gAg)` | `culture.md` bride-wealth/fines, inspector |
| `CreditSmoothing(s)` (food lent within the village in the hungry months) | `population.md` ration plan |
| `CoinType` table, `CoinStyle`, `ExchangeRate(coinA, coinB, market)` | UI, economy (M3) |
| `MoneyStockKgAg(area)`, `HoardShare(area)`, `Plunder(s, share)` | economy (M3), raids, war |
| `Mint(issuer, kgAg)`, `Debase(coin, newFineness)`, `Recoin(coin)`, `SetMintCharge(coin, rate)` | politics (M4) |
| Events: `WeighedMetalAdopted`, `CoinageFounded`, `TradeCoin`, `Debasement`, `Recoinage`, `CoinFamine`, `HoardLost` | chronicle, `culture.md` history imprints (trade boom) |

**Needs**

| From | What |
|---|---|
| `resources.md` | silver/copper/gold output of mines and refining; `jewellery`; `strongroom`; `BaseValueD` for customary ratios; Q5 (coin as a resource) is answered here: **coin is not a stockpile resource** — metal in coin form is tracked as money stock; `silver` stays bullion |
| `settlements.md` | market areas and links, monthly market exchange (pays `Monetisation` share in coin), town council and fair flags, occupations (`MoneyChanger`, `Moneylender` added as Town occupations), `Wealth` stays a designers' reference value |
| `culture.md` | `Commerce`, `Learning`, `Display`, `Hierarchy`, `Tradition`; themes; customs: bride-wealth, blood-price, great giving, gift-debt chains, year of renewal, debt-bondage, written law, scribal tradition, fair days, star/moon reckoning; the `coin and weights` and `fair circuit` innovations; `Prestige`; banner charges for coin motifs |
| `religion.md` | organised temples as issuers and treasuries, tithe, *no lending at interest*, deity emblems, persecution hooks for lenders |
| `language.md` | names for units, weights and coins; new concepts (§6.1) |
| `population.md` | deaths (lost hoards), migrant flows (debt-bondage), pestilence |
| `founding.md` | raids and plunder; nomad clans' herd standard; settling clans keep their standard for two generations |
| politics (M4) | issuers (lords, states), mint charges, debasement decisions, tribute and taxes in coin |

---

## 14. Assumptions and open questions

Assumptions: design numbers in §2.1, §4.1, §5.1, §5.3 (wear and loss), §7 and §9 are estimates to tune in a
headless run once settlements and markets exist; the money stock per head is an order-of-magnitude yardstick.

**Open questions for the owner** (recommended default in brackets):

1. **Depth:** real metal coins with weight, purity, debasement and exchange rates as designed, or a simpler
   abstract "money" per region? *(As designed: it is cheap and it is where identity and history come from.)*
2. **Coin pictures:** draw small generated coin icons on culture/settlement cards? *(Yes; a coin card later.)*
3. **Gold coins:** allow gold coinage in big trading cities late in the game? *(Yes, rare and late.)*
4. **Paper money:** never (medieval forever), with merchant notes as the most advanced form? *(Yes.)*
5. **Fantasy metals as money:** mithril or adamantine never coined, only treasure and gifts between rulers?
   *(Yes: too rare to be money.)*
6. **Debt-bondage and lenders of other faiths** as sources of conflict: on? *(On, per the dark-customs decision.)*
7. **Counting bases** other than 10 (12, 20, 60, 8): on, so peoples reckon differently? *(On.)*

---

## Sources

Research for mechanisms only; nothing in the game copies these monies.

- [Mauss] Marcel Mauss, *The Gift* (1925) — reciprocity and obligation in gift economies (general reference).
- [Polanyi] Karl Polanyi, *The Great Transformation* (1944) — reciprocity, redistribution and exchange as modes of integration (general reference).
- [Kúgildi] "kúgildi", Legal medieval Nordic lexicon (DHI Sheffield) — the cow-value standard, ratios to sheep, later 120 ells of cloth — https://www.dhi.ac.uk/lmnl/nordicheadword/displayPage/2861?browse=0
- [Vaðmál] M. Hayeur Smith, "Vaðmál and Cloth Currency in Viking and Medieval Iceland", in *Silver, Butter, Cloth* (OUP 2018) — https://doi.org/10.1093/oso/9780198827986.003.0014 ; Wadmal — https://en.wikipedia.org/wiki/Wadmal
- [Kershaw] J. Kershaw, "An early medieval dual-currency economy: bullion and coin in the Danelaw", *Antiquity* — https://www.cambridge.org/core/product/BDF1EF25BDF025EEE237C06AC97CA1A3
- [Hacksilver] Viking bullion economy, standard weights and hacksilver — https://www.medievalists.net/2025/04/viking-economy-explained/ ; https://en.wikipedia.org/wiki/Viking_coinage
- [Munro] J. Munro, "Deflation and the Petty Coinage Problem in the Late-Medieval Economy" (seigniorage and brassage) — https://www.economics.utoronto.ca/munro5/MunroPettyCoinageEEH1988.pdf
- [Munro2] J. Munro, coinage debasements as fiscal policy; inflation smaller than the debasement — https://www.economics.utoronto.ca/public/workingPapers/tecipa-456.pdf
- [Briggs] C. Briggs, *Credit and Village Society in Fourteenth-Century England* (OUP 2009) — https://eprints.soton.ac.uk/79774 ; "What proportion of an English village's population was involved in credit networks c.1377?" — https://www.repository.cam.ac.uk/items/0a8a9762-351f-42b5-b675-686483342b5e
- [Champagne] Champagne fairs: money-changers settling credit and bills at the fairs — https://en.wikipedia.org/wiki/Champagne_fairs
- [Bills] Bundesbank, *The origins of cashless payments* — https://www.bundesbank.de/resource/blob/616616/9ed646d315f7c6e0e1782d0921a838b4/mL/the-origins-of-cashless-payments-data.pdf
- [Allen] M. Allen, "Coin Finds and the English Money Supply, c. 973–1544", in *Money, Prices and Wages* (2015) — https://ideas.repec.org/h/pal/psitcp/978-1-137-39402-6_2.html ; M. Allen, *Mints and Money in Medieval England* (CUP 2012)
- [Mayhew] N. Mayhew, "Population, money supply, and the velocity of circulation in England, 1300–1700", *EcHR* 48 (1995); used with Allen's series in N. Palma, "Reconstruction of money supply over the long run: the case of England, 1270–1870", *EcHR* 71 (2018) — https://ideas.repec.org/a/bla/ehsrev/v71y2018i2p373-392.html
- Bell, Brooks & Moore, "The non-use of money in the Middle Ages" (credit alongside coin) — https://centaur.reading.ac.uk/30672/
