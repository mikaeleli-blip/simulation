# Polities: design for the first build (M4, slice 1)

> **Status (Dec 18, 2026): first build in the game.** Tiers 1–3, the 11 kinds, rulers, heirs and succession, vassals,
> loyalty, partitions, breakaways, leagues, horse-lord confederacies and tributaries are in
> (`Core/Settlements/SettlementSim.Polities.cs`, `PolityTypes.cs`). Zones of control are drawn on the map (§9, `Territory`). Builds on
> the research in `government.md`. War, armies and taxes come in slice 2 (`ROADMAP.md` M4). The names in this document
> are design labels; in the game every realm, office and ruler is named in its people's generated language, and the
> type label is plain English ("chiefdom", "kingdom").
>
> **Changed while building:** a chiefdom can also form away from any market (§3), and the culture leaning for chiefdoms
> is on the same 0.5–1 scale as the other forms. Without these only 1–5 % of people were in a realm by Year 60.

## 0. Decisions (Eli, Dec 18, 2026)
- **Rulers are named people:**
  - one ruler and one heir per realm, plus one lord for each vassal;
  - enough for dynasties, succession and civil wars, without simulating everyone.
- **Some land stays stateless:** rough hills, marsh and deep forest can stay free for centuries.
- **At most 3 tiers of vassals:** realm → great vassal → lord.
- **Dark forms are allowed:** soldier-slave regimes and slave-raiding states, behind the same world setting as the
  darkest customs. Neither is in slice 1.
- **Who may rule depends on each culture's gender roles.**
  - Men only where `Gender` ≥ 0.3, women preferred where ≤ −0.3, either between.
  - Where `Gender` is low, councils of elder women may choose the chiefs.
- **First build:** 11 kinds plus stateless land (§2).

## 1. In plain words
- Realms grow out of the central places the simulation already has.
  - **Tier 1:** a market's villages can become a **chiefdom**, a **commune** or a **temple city**.
  - **Tier 2:** a regional town's region can become a **paramount chiefdom**, a **war-king's realm** or a **clan
    confederacy**.
  - **Tier 3:** a capital's territory can become a **kingdom**.
- Whether a realm forms depends on the situation: full land, raids, surplus, trade, a temple, a threat. Which form it
  takes depends on the culture times the situation.
- Places that are hard to reach, or whose people won't be ruled, stay free.
- Each realm has a **ruler**, an **heir** and **vassal lords**. When a ruler dies, the culture's succession rule
  picks the next one. Some rules are smooth, others cause crises; partible inheritance splits the realm.
- Disloyal vassals break away in a crisis, and strong realms take in weaker neighbours. Kin peoples join by agreement;
  others are subjugated. Until armies exist (slice 2), subjugation is a simple strength comparison.
- **Nomads:** horse-lord clans unite under a khan and turn the villages they raid into tributaries.
- **Towns:** a rich town under a weak or distant lord governs itself as a commune; communes close into oligarchies;
  three or more self-governing towns on one trade network can form a league.

## 2. The 11 kinds in slice 1

| Kind | Tier | Ruled by | Selection | Notes |
|---|---|---|---|---|
| (stateless) | — | each village's headman or elders | culture custom | the default; some land stays so for centuries (§5) |
| Chiefdom | 1 | a chief from one ruling lineage | culture custom | most common first step |
| Paramount chiefdom | 2 | a chief over 2+ chiefs | culture custom | the chiefs below become vassals |
| War-king's realm | 2–3 | a king and his sworn warriors | culture custom | forms when raids are won and land is short; turns feudal (§7) |
| Feudal kingdom | 3 | a king over hereditary vassal lords | culture custom, usually eldest child | from a war-king's realm after 2 successions where grants are inherited |
| Temple city | 1–2 | a council of priests | omen, lot or co-option | needs a town with a great temple and a rich temple store |
| Commune | 1 | an elected council of householders | election | needs a town of 2,000+ and no near overlord |
| Merchant oligarchy | 1 | a closed council of great families | co-option | from a rich, old commune (§7) |
| City league | 3 | a diet of member towns | consensus; the largest town presides | ≥ 3 self-governing towns linked by trade |
| Clan confederacy | 2–3 | a council of lineage chiefs | rotation or elders; women's council if `Gender` ≤ −0.3 | kin-based, egalitarian peoples |
| Horse-lord confederacy | nomad | a khan over clan chiefs | acclaim by the riders | ≥ 3 horse-lord clans; takes villages as tributaries |

## 3. When a realm forms

**Once a year, for a tenth of the candidates in turn** (a decade covers them all):
- **Tier 1:** a market whose place isn't in a realm. Members are its market area (`MarketOf`).
- **Tier 1, away from markets:** a village of 150+ people outside any market area that is the biggest within a day's
  walk. Members are the free places outside market areas within a day and a half (33 km); they need at least
  **1,000 people**. Its `old` term is 0.5 (no market years to count). The world is sparse (the median such village has
  about 500 people within a day's walk), so a chief's reach is wider than a market's.
- **Tier 2:** a regional town (`HubId < 0`). Members are its region's places and tier-1 realms.
- **Tier 3:** a capital (`CapitalOf < 0`). Members are its territory's regional realms.

For a candidate seat `c` with member set `M`, compute a score for each form (§4). The best score `S` must be at least
**0.6**, and the members must hold at least **1,500 people at tier 1**, **8,000 at tier 2** and **40,000 at tier 3**.
If so, the realm forms with a chance of **8 % a year**, so it lags the conditions by about 12 years.

**The situation terms**, each from 0 to 1:

| Term | Meaning | Measure |
|---|---|---|
| `full` | land is full (Carneiro) | share of members' households in places with `LandRatio` ≥ 0.9 |
| `raid` | raids won or suffered (Olson, threat) | raids involving members in the last 20 years ÷ (members ÷ 10), capped at 1 |
| `trade` | trade wealth | seat's `TradeValue` ÷ (500 d × seat households), capped at 1 |
| `temple` | temple wealth | 0.5 for a temple at the seat, 1 for a great temple; × min(1, `TempleKg` ÷ (20 kg × seat people)) |
| `threat` | a realm next door | a realm of another people within 3 days' walk: 1; within 6 days: 0.5 |
| `old` | an established centre | min(1, years the seat has had its market ÷ 30) |
| `kin` | members of one people | share of member people in the seat's culture group |

**Who joins:**
- **Kin join by agreement.** A member place of the same culture group joins if its terrain friction is at most 1.8
  (§5). Its headman, or its chief if it is a tier-1 realm, becomes a vassal with **loyalty 0.8**.
- **Others join only by subjugation.** The seat's people must have at least 2× the place's people within the member
  set, and the seat culture's `Martial` must be above −0.2. The place becomes a vassal with **loyalty 0.4**, and its
  culture gets a `Conquered` memory event.
- **Too rough and unwilling:** places with friction above 1.8 stay free unless they are the seat's own people within
  30 km.

## 4. Which form it takes

`Score(form) = Lean(form) × Situation(form)`.
- `Lean` is the culture's leaning from `culture.md` §4.2, rescaled so a typical culture scores 0.5–1.
- The form with the highest score wins. When the top two are within 10 % of each other, pick randomly with weights.

| Form | Gate | Situation multiplier |
|---|---|---|
| Chiefdom (t1) | — | 0.4 + 0.3·full + 0.3·raid + 0.2·old + 0.2·threat |
| Commune (t1) | seat is a Town, ≥ 2,000 people, no overlord within 8 days | 0.3 + 0.8·trade + 0.2·old − 0.3·raid |
| Temple city (t1–2) | seat has a temple; `temple` ≥ 0.3 | 0.2 + 1.0·temple |
| Paramount chiefdom (t2) | ≥ 2 tier-1 realms among the members | 0.5 + 0.3·full + 0.3·raid + 0.2·threat |
| War-king's realm (t2–3) | `Martial` ≥ 0 | 0.3 + 0.6·raid + 0.4·full + 0.2·threat |
| Clan confederacy (t2–3) | `Kinship` ≥ 0.2, `Hierarchy` ≤ 0.2 | 0.4 + 0.5·threat + 0.3·kin + 0.2·raid |
| Kingdom (t3) | — | 0.4 + 0.3·full + 0.3·raid + 0.2·old |
| City league (t3) | ≥ 3 communes or oligarchies within 2 trade links | 0.3 + 0.7·(their mean `trade`) + 0.3·raid on their traders |
| Horse-lord confederacy | ≥ 3 HorseLords clans within 400 km, ≥ 2 RaidWon memories among them | 0.4 + 0.6·raid |

At tier 3 the kingdom is a war-king's realm or a feudal kingdom; §7 decides which.

## 5. Stateless land
- A place's **friction** is the travel terrain cost of its cell (`Travel.TerrainCost` for foot): open land about 1,
  forest 1.5–1.8, alpine 2+, wetland 2.5, plus slope.
- Above **1.8**, a realm can only take the place with the agreement of its own people (same culture group, within
  30 km).
- Nomad tributaries come only from open land (friction ≤ 1.3).
- **Target:** 15–30 % of people still free at Year 300, most of them in hills, marsh and deep forest (`government.md`
  §3).

## 6. Rulers, heirs and succession

**People.**
- A `Person` has: name (`LanguageGen.GivenName`), sex, birth year, dynasty id, realm and role (ruler, heir or lord).
- A dynasty's name comes from the founder's name or the seat.
- **Yearly death chance** = 0.010 × exp(0.075·(age − 20)) (adult mortality from the population model). This gives
  about 1 % at 20, 2 % at 30, 4.5 % at 40 and 9.5 % at 50.
- A new ruler is 18–45 at accession.
- Rulers are chosen by the culture's gender rule (§0).

**Heirs.**
- At accession, roll 0–4 eligible children (Poisson, mean 2) for hereditary rules. The heir is picked by the rule.
- A ruler who dies before the heir is 16 leaves a **minor heir**: a regency, with crisis risk +15 %.

**Succession**, from the culture's `Leadership` and `Inheritance` customs (`culture.md` §4.3):

| Culture customs | Rule | Crisis chance | Partition |
|---|---|---|---|
| hereditary + eldest | eldest child | 5 % | — |
| hereditary + equal sons or all children | all children | 10 % | the realm is split among up to 3 heirs, each a new realm of the same dynasty |
| hereditary + youngest | youngest child | 8 % | — |
| mother's line, or sister's son | sister's son | 8 % | — |
| hereditary + family council | best of the kin (tanistry) | 15 % | — |
| rotation | next lineage in turn | 20 % | — |
| elders or council | chosen by the council from the elite | 8 % | — |
| elected | chosen from the householders (republics) | 3 % | — |
| acclaimed | the strongest war leader | 30 % | 30 % chance the realm splits in two |
| omen or lot | priests' choice, or lot | 4 % | — |
| contest | trial or duel | 15 % | — |

**A crisis** does all of these:
- every vassal loses 0.2 loyalty;
- vassals under **0.4** break away and become free realms of their own;
- with 20 % chance a rival from another lineage takes the throne, founding a new dynasty.

## 7. Vassals, loyalty and joining

**Loyalty** moves 10 % a year toward a target:
- 0.5 to start
- +0.2 if the vassal is of the ruler's people
- +0.1 if it shares the ruler's faith
- −0.2 × (days to the seat ÷ 10)
- +0.1 × (ruler's years on the throne ÷ 10), at most +0.2
- −0.2 for a minor or contested ruler

**Depth.** A realm absorbing one that has its own vassals keeps at most 3 tiers. Anything deeper is folded into the
lowest lord.

**Joining.** Each decade a realm may take in a free place or smaller realm on its border.
- Same culture group → by agreement, if its loyalty target would be ≥ 0.5.
- Otherwise by subjugation, if the realm's people ≥ 3× the target's and its culture's `Martial` > 0. Subjugation
  becomes real war in slice 2.

**Form drift** (yearly checks):
- **War-king → feudal kingdom** after 2 successions in which the culture's inheritance custom passes land to heirs
  (any hereditary custom).
- **Commune → merchant oligarchy** after 40+ years with `trade` ≥ 0.6: 2 % a year.
- **Paramount chiefdom → kingdom** when it becomes tier 3.
- **Temple city → chiefdom or commune** if temple wealth falls below 0.2 for 20 years.
- **Clan confederacy → war-king's realm** if a war leader wins 3 raids in 10 years: 5 % chance each time.

## 8. Nomads
- A **horse-lord confederacy** forms from 3+ `HorseLords` clans (§4). Its khan is chosen by acclaim, so crises are
  frequent.
- **Tributaries:** a village raided 2+ times in 10 years by the confederacy's clans, on open land and within 10 days'
  ride of a clan, becomes a tributary. It keeps its headman.
- **Tribute:** 10 % of the tributary's net grain goes to the clans (Olson's stationary bandit), and its raid chance
  drops to a quarter.
- When the khan's line has a crisis, tributaries go free.

## 9. What the player sees
- **Chronicle:**
  - "In Year 74 Hama of Vobor makes himself chief of 23 villages."
  - "The kingdom of Tupaweb is proclaimed."
  - "Hama dies; his realm is divided among his three sons."
  - "Choye breaks away from Tupaweb."
- **Hover text** (shared `SettlementSystem.Describe`, one or two lines):
  - "Part of the chiefdom of Vobor · chief Hama (51), since Year 74 · heir: Sara (19)"
  - on a seat: "Seat of the kingdom of Tupaweb · 6 vassals · 48,000 people"
- **For the UI** (read-only; the sim steps on the main thread):
  - `Sim.Polities` (list of `Polity`), `St.Polity[s]` (the lowest realm a place belongs to, −1 = free),
    `St.Tributary[s]`
  - `Sim.PolityOf(s)`, `Sim.RealmOf(s)` (top realm), `Sim.TopOf(p)`, `Sim.KindLabel(p)`, `Sim.RulerTitle(p)`,
    `Sim.RuleLabel(rule)`, `Sim.RealmLines(s, year)` (ready-made text), `p.Ruler` (name, born, heir), `p.Vassals`,
    `p.RealmPeople`, `p.Hue/Sat/Val` (the realm's colour)
  - `PolityVersion` changes whenever realms change
- **Zones of control** (`SettlementSim.Territory.cs`): `Sim.Territory` is a 4 km grid (`TerritoryW` × `TerritoryH`,
  `TerritoryKm`) of the realm that holds each cell (−1 settled free land, −2 nobody's). It is rebuilt when realms change
  and every 10 years, by a cost-weighted spread from every place: hamlets reach 6 km, villages 9, towns 16, cities 24
  (+3 for a market, ×1.3 inside a realm), measured in walking cost over the terrain, so mountains and water hold borders.
  Horse-lord clans in a realm claim open grass and steppe up to 70 km. `TerritoryVersion` counts rebuilds.
- **On the map** (`Game/RealmLayer.cs`): each realm's land is tinted in its own colour (spread round the colour wheel so
  neighbours differ, and kept out of the land's greens; a vassal's a shade darker), with ink
  borders between realms and faint ones between a realm's vassals. B toggles it (`RealmLayer.ShowRealms`).
  Free and wild land stay untinted.

## 10. Data
```csharp
public enum GovKind : byte { Chiefdom, Paramount, WarKing, Feudal, TempleCity, Commune, Oligarchy, CityLeague,
                             ClanConfederacy, HorseLords }
public sealed class Polity
{
    public int Id, Seat, Culture, Faith, Liege = -1, Tier, Ruler, Heir, Dynasty;  // Liege: the realm it serves (−1 = top)
    public GovKind Kind; public byte Succession; public float Loyalty;            // loyalty to its liege
    public string Name, Gloss; public byte[] NamePh;
    public short Founded, RulerSince, Successions; public float CrisisUntil;
    public readonly List<int> Vassals = new List<int>(); public int Places, People;
}
public struct Person { public int Name, Dynasty, Polity; public short Born; public bool Female; public byte Role; }
// SettlementStore: int[] Polity (the lowest realm it belongs to); -1 = free
```

**Cost:** a few thousand realms at most. Yearly loops are O(realms + places), well within budget.

## 11. Calibration targets (headless, 300 years)

| Year | Realms | Share of people in a realm | Notes |
|---|---|---|---|
| 50 | 20–40 chiefdoms | 15–30 % | first communes unlikely |
| 150 | first paramount chiefdoms and war-kings | 40–60 % | 1+ horse-lord confederacy if clans exist; 1+ temple city |
| 300 | 3–10 kingdoms; 1–5 communes or oligarchies; 0–2 leagues | 70–85 % | stateless 15–30 % in rough land; ≥ 1 partition and ≥ 1 breakaway in the chronicle |

## 12. Build order
1. Data: `Polity`, `Person`, `St.Polity`, names and chronicle lines.
2. Tier-1 formation and joining; rulers and succession. Then a headless check.
3. Tiers 2–3, vassals, loyalty and crises. Headless check.
4. Communes, oligarchies, temple cities and leagues.
5. Horse-lord confederacy and tributaries.
6. Hover text and API; LOG request to Codex for borders; Unity check; docs and board.
