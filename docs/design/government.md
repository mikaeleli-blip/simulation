# Government types: research for the polities milestone (M4)

> **Status (Dec 18, 2026): research, not yet a design.** This is the groundwork for M4. It covers which kinds of
> government should be able to form, what makes each one form, how they change into each other, and how that maps
> onto what the simulation already tracks. It ends with a recommended build order and open questions for Eli.
>
> The names here are research labels taken from real history and anthropology, used only for the *mechanisms*. In the
> game every people names its own offices and realms in its own generated language; nothing real-world shows up on
> screen (`people-culture` brief, "pure fantasy").

## 0. In plain words

- **A government is a few dials, not a fixed list.** The dials are: who holds power, why people accept it, how the
  next ruler is chosen, how the land hangs together, where the money comes from and who fights. "Kingdom",
  "republic" and "horse-lord confederacy" are just the names of common settings of those dials. Building it this
  way gives many believable variants from a small amount of code, and lets a state drift from one type to another.
- **About 40 kinds are possible** in a medieval world without magic. They fall into 9 families (§2): life before the
  state, chiefdoms, monarchies, theocracies, town governments, leagues, nomad powers, military regimes and empires.
- **States do not form on their own.** They form where the land is full and fenced in, raiders become rulers, a
  centre holds surplus, trade wealth piles up, a temple owns land, or nomads conquer farmers (§3). Where none of these
  hold, and in rough hills, people stay stateless. That should be allowed to last for centuries.
- **Culture tilts the form; the situation decides it.** `culture.md` §4.2 already scores 7 forms from culture.
  The research adds the situation side:
  - towns rich in trade lean to republics and leagues;
  - warlike, land-poor regions lean to kings;
  - temple-rich centres lean to priests;
  - nomads lean to horse-lord rule.
- **Governments cycle.** Kingdoms fragment and re-form, republics close into oligarchies, strongmen take over feuding
  towns, conquering nomads go soft in three or four generations, and population booms breed too many nobles and then
  civil war. Our population model already produces the booms (§4).

---

## 1. The dials (how to model a government)

Political anthropology's classic ladder is Service's four levels: band, tribe, chiefdom, state. It is still useful,
though it is too simple for the full range of real cases. Here it becomes the first dial (scale). The others come
from classical political theory, Weber and medieval history.

| Dial | Settings | Read from (sim) |
|---|---|---|
| **Scale** | free village · chiefdom (simple, then paramount) · state · empire or hegemony | number of places and people under one centre; `HubId`, `RegionPop`, `CapitalOf` |
| **Who rules** | one · few · many. The "few" can be elders, a warrior nobility, priests, merchants, landholders, slave-soldiers or knight-monks | culture axes + who holds the wealth (land, trade, temple, herds) |
| **Legitimacy** (Weber) | tradition and lineage · charisma and valour · sacred (gods, omens) · law and election · wealth | culture.md §4.3 legitimacy weights; faith `ClergyPower`, `Fervor` |
| **Succession / selection** | eldest child, all children (partition), brothers first (seniority), best of the kin (tanistry), youngest, sister's son, chosen by electors or council or assembly, army acclaim, lot or omen, co-option, rotation among lineages, closed hereditary council, picked from a soldier corps | culture `Inheritance`, `Leadership` customs (culture.md §4.3) |
| **Territory** | single core · vassals (hereditary fiefs) · revocable service grants · league of equals · tributaries left in place · overlapping overlordships · ritual reach wider than real control | distance, roads, terrain friction |
| **Finance** | staple (grain tribute, stores) · wealth (prestige goods) · tolls and trade · land tax · tithe and temple land · plunder or tribute from outsiders | grain stores, `TradeValue`, `TempleKg`, raids |
| **Who fights** | all free men · a lord's retinue · knights on fiefs · town militia · riders · hired companies · slave-soldiers · knight-monks | `Martial`, horses, wealth, faith |

**The named types are presets of these dials.** A "feudal kingdom", for example, is: one ruler · tradition and
lineage · eldest child · hereditary fiefs · staple finance and land tax · knights. A state changes type when its dials
move. A council closes to the old families, fiefs become hereditary, or a general seizes the throne.

Two classical ideas set the "who rules" dial:
- **Polybius's cycle.** He grouped constitutions as rule by one, the few or the many, each in a good and a bad form.
  He held that each one decays into the next in a cycle.
- **Weber's three kinds of authority.** Charismatic authority rests on the leader's personal qualities, traditional
  authority on long custom, and rational-legal authority on the office and its rules. They rarely appear pure.

---

## 2. Catalogue: what can form

For each kind: what it is, the real-world basis (mechanism only), the conditions in our world that produce it, and
what it tends to turn into. **★ = recommended for the first M4 build** (§6).

### A. Before the state (self-rule)

| Kind | What it is | Basis | Forms when | Tends to become |
|---|---|---|---|---|
| **Free villages** ★ | each village rules itself: headman or elders | the Year-1 default | always, until a centre pulls neighbours in | chiefdom |
| **Feuding lineages** | no chief at all; kin groups balance each other, with feud, compensation and assemblies | segmentary lineage societies | `Kinship` high, `Hierarchy` low, feud or compensation law, herding or hill land | clan confederacy; invites an outside arbiter (below) |
| **Assembly commonwealth** | chieftains hold seats in a common assembly that makes law and judges, but nothing enforces it | Iceland's Althing, c. 930–1262: chieftains (goðar) made common law and judged cases there, and there was no executive to enforce it | an island or isolated settler land; assembly law; `Hierarchy` low to mid; no outside threat | rival chieftains grow into lords, then submission to a king (Iceland pledged fealty to Norway in the 13th century) |
| **Hill refuges** | people in rugged land keep the state at arm's length | Scott's *Art of Not Being Governed* treats hill peoples as runaways from state-making, using rough terrain and mobility to stay out of reach | terrain friction high (alpine, deep forest, wetland), a state in the lowlands, `Mobility` or swidden farming | stays stateless; trades with and raids the lowlands |

The chieftaincies of Iceland are a useful mechanism. A chieftaincy (goðorð) was property: it could be bought, sold,
borrowed or inherited. A free man chose which chieftain of his district to follow. In the game this is a "free
following" rule for low-hierarchy settler peoples.

### B. Chiefdoms

Carneiro's short definition of a chiefdom is a number of villages under the permanent control of a paramount chief.
Chiefdoms have permanent leadership, central decisions and a hierarchy, and their chief usually comes from one ruling
lineage.

| Kind | What it is | Forms when | Tends to become |
|---|---|---|---|
| **Simple chiefdom** ★ | one central village's chief over 5–30 villages, kin-based | a market or shrine centre, density, raids or a shared threat (§3) | paramount chiefdom; breaks up at the chief's death |
| **Paramount chiefdom** ★ | a chief over sub-chiefs over villages; tribute passed upward | 2+ simple chiefdoms under one, a town | kingdom |
| **Sacred chiefdom** | the chief's power is ritual: he keeps the rites, rain or harvest | `sacred kingship` custom, `Piety` high, a great shrine | sacred kingship, temple state |
| **Segmentary state** | the ritual reach goes far beyond the real control; outer places honour the centre but rule themselves | Southall's segmentary state, where ritual suzerainty and political sovereignty do not coincide. Stateless neighbours could even invite a king to rule them | a sacred centre plus weak roads or many peoples | sacred kingship or mandala realm |

**Two ways a chief pays for power** (Earle): **staple finance** (stored grain and food from tribute) and **wealth
finance** (prestige goods). Chiefdoms on grain land lean to staple, chiefdoms on trade routes or near
iron or salt lean to wealth. This decides whether the chief's power sits in granaries (`Granary`) or in the market
(`TradeValue`).

### C. Monarchies

| Kind | What it is | Basis | Forms when | Tends to become |
|---|---|---|---|---|
| **War-king (retinue kingdom)** ★ | a king with a sworn war band, paid in loot and gifts | early kingdoms; Olson's "stationary bandit" | a raiding chief wins a region; `Martial` high | feudal or service-grant kingdom; breaks up at succession |
| **Feudal kingdom** ★ | land granted to warriors in return for service; the grants become hereditary; several tiers of vassals | medieval Europe | a war-king's grants pass to heirs; heavy cavalry; `Property` high | fragmentation (strong vassals) or centralisation |
| **Service-grant kingdom** | officers get the *revenue* of land for service, not the land; grants can be revoked or moved | iqta (and timar): tax revenue from land granted for a time to army officers instead of pay. In law the grants were not hereditary and needed confirmation from above | coin, a literate court, `Tightness` | feudal (grants turn hereditary) or bureaucratic |
| **Bureaucratic monarchy** | salaried literate officials, written law, taxes in coin | (standard history) | `scribal tradition`, `written law`, coin, `Learning` high, a city capital | empire; decay into service grants |
| **Sacred kingship** | the king is holy, a channel to the gods; rites tie the realm together | sacred kingship custom (culture.md §1.4 pool U) | `Piety` + `Hierarchy` high, a great temple at the capital | theocracy if the priests win |
| **Elective monarchy** | great lords or an assembly choose the king; the throne is weak, the electors strong | The Holy Roman Empire's king was chosen by a small group of the greatest princes, the prince-electors. The Kingdom of Poland was elective from 1573 to 1795 | `elected` or `council` leadership custom, strong vassals, a dynasty dies out | feudal fragmentation, or a dynasty that keeps winning |
| **Partition realm** | the realm is divided among all sons at each death | Frankish-style partible inheritance; Rus' succession by seniority led to repeated wars over the throne | `partible` inheritance custom | many small kingdoms; reunification by conquest |
| **Co-rule (diarchy)** | two kings at once, from two lineages | (standard history: Sparta) | two strong lineages or a merger of two chiefdoms | one line wins |

### D. Theocracies

`religion.md` already has `ClergyPower`, `TheocracyScore` and priest-kings (§4.4).

| Kind | What it is | Forms when | Tends to become |
|---|---|---|---|
| **Temple city** ★ | a council of priests rules a town and the temple's land | `GreatTemple` at the seat, temple land ≥ 20 %, no secular lord (religion.md `TheocracyScore`); `ClergyPower` high | priest-king; secular lords take over when the temple is poor |
| **Priest-king** | the ruling lineage *is* the priesthood | hereditary priests + `Hierarchy` ≥ 0.4 (religion.md) | sacred kingship |
| **Prophet state** | a prophet's following becomes a state; the prophet's heirs or companions rule | a prophet event (religion.md) + crisis (famine, plague, conquest). Weber: charisma fades when the leader dies and must be made routine | dynasty (prophet's line), council of elders, or split |
| **Order state** | celibate knight-monks rule conquered frontier land; members are recruited, not born | Teutonic Order: a Catholic military order whose sovereign state in Prussia was formed by continuous conquest | a militant universal faith, a frontier with unbelievers, holy-war custom | secular duchy (the order's master turns lord) |
| **Oracle or lot council** | decisions and offices by oracle, omen or lot, run by priests | `chosen by omen or priests`, oracles custom | temple city |

### E. Town governments

These need towns (`Tier.Town`+), and most need trade wealth: Tilly's "capital-intensive" path. In regions where
merchants and capital dominated, city-states arose (Venice is his example).

| Kind | What it is | Basis | Forms when | Tends to become |
|---|---|---|---|---|
| **Commune** ★ | the townsmen's sworn association: elected consuls, councils, statutes; rules the nearby countryside | Italian communes: a self-governing community with magistrates and councils, often holding the land around | a town of 2,000+ with `Commerce` high, a distant or weak lord, `mutual-aid brotherhoods` or guilds | merchant oligarchy, strongman, or absorbed by a lord |
| **Merchant oligarchy** ★ | a council of the great families rules; the council closes to newcomers | Venice: in 1297 the Serrata limited the Great Council to the families already in it. This made Venice an oligarchy and shut out most citizens | commune + great trade wealth + a few dominant families | stable for centuries (Venice) or revolt |
| **Prince-on-contract republic** | an assembly hires and fires a war-prince; officials are elected | Novgorod: from 1136 its assembly (veche) chose and dismissed princes and elected the mayor (posadnik) | a trade city needing an army; `Martial` low; neighbours with princes | boyar oligarchy; conquered |
| **Guild republic** | the craft and merchant guilds hold the offices | (Florence-style, mechanism) | many crafts (`Guildhall`), `Collective` mid | oligarchy or strongman |
| **Strongman rule (signoria)** | a lord takes over a feuding commune, often with popular support | Italian signorie (13th–15th c.); towns swung back and forth between communes and lordships | commune + factional violence (feud custom, riots) + a war leader | hereditary principality, or back to commune |
| **Peasant republic** | free farmers' parishes rule themselves; no lords | Frisian freedom: no serfdom, feudal dues or lords' taxes, and elected judges. Dithmarschen was a commoners' republic from 1227 to 1559 | marsh, coast or mountain land (hard for knights), `Property` = freehold, `Hierarchy` low, a militia | league of peasant republics, or petty lords rise from within, or conquest. The Swiss survived thanks to geography and poverty |

### F. Leagues and confederations

| Kind | What it is | Basis | Forms when | Tends to become |
|---|---|---|---|---|
| **City league** ★ | towns bound by trade; a diet decides by consensus; no capital army or treasury | Hansa: a loose confederation of city-states with a diet that met from 1356 and worked by consensus, yet able to blockade and make war on kings | ≥ 3 towns on one trade network, `Commerce` high, pirates or greedy lords (culture.md `CityLeague`) | dissolves when a strong state rises |
| **Clan confederacy** ★ | lineages or peoples with a shared council and law; no king | Haudenosaunee: a 50-chief council under a constitution (the Great Law), with chiefs chosen, and removable, by clan mothers | `Kinship` high, rotation or elders custom, a common enemy; a women's council if `Gender` ≤ −0.3 | kingdom under a war leader, or stays |
| **Defensive league of communities** | rural valleys and towns swear mutual defence | Swiss Federal Charter of 1291: Uri, Schwyz and Unterwalden swore mutual defence; the league grew by adding members | peasant republics + a threatening lord + mountain passes | confederation that conquers its neighbours |
| **War-leader's confederation** | tribes elect one war chief for a campaign or a lifetime | (mechanism) | many chiefdoms + a big threat or a big chance for loot | kingdom (the war chief keeps the title) |

### G. Nomad powers

| Kind | What it is | Basis | Forms when | Tends to become |
|---|---|---|---|---|
| **Horse-lord confederacy** ★ | clans under one khan: an autocrat toward outsiders, a federation inside | The Xiongnu court ran war and foreign affairs and left home affairs to the tribal leaders. Barfield calls it an imperial confederacy | ≥ 3 `HorseLords` clans + raids won + rich farmers within reach (culture.md `HorseLordRule`) | shadow empire or conquest dynasty; breaks up at the khan's death |
| **Shadow empire** | nomads squeeze tribute from a settled state without conquering it | Barfield's "exogenous" empires extract tribute from their settled neighbours (the Xiongnu and China) | horse-lord confederacy next to a rich kingdom or empire | conquest dynasty or collapse when the neighbour falls |
| **Conquest dynasty** | nomad conquerors rule farmers and cities; adopt their ways over generations | Ibn Khaldun: tribal peoples' cohesion (asabiyya) let them conquer cities, then they lost it in urban life and were overthrown by new tribes | a horse-lord confederacy beats a kingdom | ordinary kingdom of the conquered culture's type, then replaced by new nomads (§4) |

### H. Military regimes

| Kind | What it is | Basis | Forms when | Tends to become |
|---|---|---|---|---|
| **Warlord** | a strong armed man holds a region by force; no legitimacy yet | Olson: a "roving bandit" settles down to tax rather than plunder, because a stable take pays better | collapse of a state, raids, civil war | dynasty (Olson: a stable dynasty is how a bandit becomes a king) |
| **Soldier-slave regime** | an elite corps of bought and trained soldiers rules; rulers come from the corps, not by birth | The Mamluk Sultanate (1250–1517) was ruled by a caste of freed slave-soldiers under a sultan. A sultan's son could not count on his father's household, so the throne seldom passed father to son | `slavery of captives`, a rich state that buys soldiers from far peoples | the corps rules for centuries, or a strong sultan makes it hereditary |
| **Mercenary captain** | a hired company's captain takes the city that hired him | (mechanism, Italian condottieri) | rich city + `hired guard companies` + weak commune | strongman rule (signoria) |

### I. Empires and overlordship

Tilly: "coercion-intensive" paths gave empires and princedoms, "capital-intensive" ones gave city-states, and
"capitalized coercion", which combines both, won in the end. The same three outcomes should exist here.

| Kind | What it is | Basis | Forms when | Tends to become |
|---|---|---|---|---|
| **Tributary (hegemonic) empire** | conquered rulers stay in place and pay tribute and troops; almost no provincial government | Aztec Triple Alliance: conquered rulers kept their cities as long as they paid tribute and sent troops | a strong kingdom or city league conquers many chiefdoms; weak roads | breaks apart when the centre weakens |
| **Overlapping overlordships (mandala)** | small realms owe loyalty to one or several overlords at once; borders blur; power fades with distance | Southeast Asian mandala: overlapping spheres of influence built on personal ties | many small kingdoms, long distances, sacred kingship | always shifting |
| **Bureaucratic empire** | provinces under appointed governors, roads, a coin, a written law | (standard history) | bureaucratic monarchy + conquest + `Learning` | breaks into successor kingdoms (§4) |
| **Personal union** | two realms share one ruler by inheritance or marriage, but keep their own laws | (standard history) | a dynasty inherits a second throne | one realm absorbs the other, or they part |

---

## 3. What makes states form at all

Several mechanisms, and they work together. Carneiro himself later argued that the same four or five factors act
jointly, not one alone.

| Mechanism | Idea | Sim inputs | Effect |
|---|---|---|---|
| **Circumscription** | land hemmed in by mountains, desert or sea, plus growing population, means war; losers can't leave, so they are absorbed (Carneiro). Hotly debated: a 2016 cross-cultural test found it plausible in some cases but no support for it as a general rule | `LandRatio` near 1 across a region; few free cells within a frontier leap; `EnvClass` barriers; density | consolidation chance ↑; favours kings and chiefs |
| **Social circumscription** | the same when *neighbours*, not terrain, block the way out (Carneiro's later version) | land full + neighbouring peoples or states all around | same |
| **Stationary bandit** | raiders do better taxing a place every year than looting it once, so they stay as rulers (Olson) | repeated raids on the same villages (`LastRaidedBy`), raider wins | raiding clan or warlord becomes a chief or king over its victims |
| **Surplus at a centre** | stored grain lets a chief feed followers (staple finance) | grain stores at a market or temple; `Granary` | chiefdom; later kingdom |
| **Trade wealth** | merchants and tolls pay for walls and militia (wealth finance; Tilly's capital) | `TradeValue`, towns, guilds, harbours | commune, oligarchy, league |
| **Temple wealth** | land given to the gods gives priests power | `TempleKg`, temple land, `ClergyPower` | temple city, priest-king |
| **Invitation** | stateless peoples invite a king from outside to settle their quarrels (Southall's Alur) | feud custom + a neighbour with a respected king | chiefdom of a foreign dynasty |
| **Nomad conquest** | strong-cohesion riders conquer farmers (Ibn Khaldun) | `HorseLords` clans, raids won, rich farmland in reach | conquest dynasty |
| **Threat** | a common enemy pushes neighbours to unite | raids by others, a growing state next door | league, confederacy, war-leader |

**Where states should *not* form:** high terrain friction (alpine, deep forest, marsh), low density, no surplus,
`Mobility` high. Scott calls this "friction of terrain". These places should stay stateless or semi-free for
centuries, trading with and raiding the lowland states.

**Pace check:** the design says first kingdoms after 1–3 centuries (people-culture brief). Our world reaches regional
towns by Year ~50 and regional capitals by ~150 (`settlements.md` build note), so chiefdoms from about Year 50–150
and kingdoms from about 150–300 fit.

---

## 4. How governments change (transitions and cycles)

| From → To | Trigger | Basis |
|---|---|---|
| chiefdom → kingdom | paramount chief over ≥ 2 chiefdoms + a town + warriors kept from tribute | Service's ladder (§1) |
| war-king → feudal | grants of land to warriors pass to heirs | European feudalism |
| service-grant → feudal | officers make their grants hereditary | iqta, made hereditary in India under Firuz Shah Tughlaq (§2C) |
| feudal → fragmentation | weak king, strong vassals, a minor or contested heir; partible inheritance | Rus' succession by seniority led to many succession wars (§2C) |
| fragmentation → kingdom | one vassal wins the wars | standard history |
| commune → oligarchy | the great families close the council | Venice 1297 (§2E) |
| commune ⇄ strongman | factions fight; a lord promises order; later the lordship falls | Italian towns swung between communes and signorie (§2E) |
| peasant republic → lords or conquest | rich farmers turn into petty lords, or a prince conquers | Peasant republics ended when some farmers made themselves lords or princes annexed them |
| charisma → routine | the prophet or founder dies | Weber's routinisation (§1) |
| nomad dynasty → soft → replaced | cohesion fades in three or four generations of city life | Ibn Khaldun (§2G) |
| boom → crisis | population grows to the land's limit; nobles multiply faster than their incomes; famine and civil war; then recovery | Turchin & Nefedov's "secular cycles": long waves of growth, then stagnation and state crisis, typically about 300 years |
| any → tyranny → aristocracy → … | rule by one, few or many each decays | Polybius (§1); a flavour for drift, not a fixed law |
| republic → empire | a city league or commune conquers a wide hinterland | standard history (Venice's mainland, Swiss conquests) |
| empire → successor kingdoms | the centre weakens; provinces keep their governors | standard history |

**Turchin's cycle fits our model closely.** We already simulate land filling, prices, hunger and the pestilence. If
M4 counts the noble households a realm supports, elite overproduction can be computed directly. Too many nobles for
the land's surplus gives a civil war risk.

**Succession is where most realms break.** Many inheritance rules (partition, brothers-before-sons, election, army
acclaim) produce crises on purpose. The rule a culture uses should set how often its realms split and how long they
last.

| Succession rule | Crisis risk | Fragmentation | Typical of |
|---|---|---|---|
| eldest child (primogeniture) | low (minors, no heir) | low | feudal kingdom |
| all children (partible) | mid | **high** (realm divided) | war-king, partition realm |
| brothers first (seniority / rotation) | **high** (uncles vs nephews) | mid | horse-lord, early kingdoms |
| best of the royal kin (tanistry) | mid (rivals fight) | low | chiefdom, clan kingdom |
| sister's son (matrilineal) | low to mid | low | matrilineal peoples |
| electors or council | mid (bought votes) | low; the throne weakens over time | elective monarchy |
| assembly election | low | none | commune, peasant republic |
| army acclaim | **high** | mid | warlord, horse-lord |
| omen or lot | low | none | temple city, oracle council |
| co-option (the council fills its own seats) | low | none | merchant oligarchy |
| picked from the soldier corps | mid (emirs fight) | low | soldier-slave regime |

---

## 5. Mapping to the simulation

### 5.1 What exists now
- **Culture.** 16 axes, ~200 customs including leadership, inheritance, law and war (`CultureData.cs`).
  `culture.md` §4.2 `PolityLeaning` scores 7 forms: Chiefdom, Kingdom, Republic, Theocracy, ClanConfederacy,
  HorseLordRule, CityLeague. §4.3 gives succession, office, courts, unfree labour, legitimacy.
- **Faith.** `ClergyPower`, `TheocracyScore`, `Legitimacy`, holy war, `AdoptStateFaith` (`religion.md` §4.4).
- **Settlements.** Tiers, markets, regional towns and capitals (`HubId`, `CapitalOf`, `RegionPop`, `Region2Pop`),
  cities. Buildings: `Palisade`, `StoneWall`, `Keep`, `Castle`, `Temple`, `GreatTemple`, `Guildhall`, `Harbour`,
  `Fair`, `Granary`.
- **Economy.** Grain stores, prices, `TradeValue`, roads, temple stores (`TempleKg`).
- **Nomads.** `ClanKind` (Herders, HorseLords, CamelTribe, Hunters), raids with Raided and RaidWon memories.

### 5.2 Proposed two-step rule (for the M4 design)
1. **Does a polity form or grow here?** Once a decade per region, score consolidation from §3:
   - circumscription
   - surplus at a centre
   - raids
   - a regional town or capital
   - a threat
   - culture's `Hierarchy`

   Above a threshold, the centre's leader takes the neighbours in. This happens by agreement when kin or culture is
   shared, otherwise by conquest. Stateless land stays stateless where friction is high.
2. **What form does it take?** Score = culture's `PolityLeaning[form]` (existing) × a **situation multiplier**
   (new). For example:

| Form | Situation multiplier (sketch) |
|---|---|
| Chiefdom | 1 (the default first step) |
| Kingdom (war-king / feudal) | 1 + 0.5·[raids won in 20 yrs] + 0.5·circumscription + 0.3·[land-poor nobles], × 0.5 if the seat is a trade town |
| Republic (commune / oligarchy) | needs a Town seat; 1 + trade wealth per head + 0.5·[weak or distant overlord]; oligarchy when the top 5 families hold > 50 % of the wealth |
| Theocracy (temple city) | religion.md `TheocracyScore` × (1 + `Fervor`) |
| Clan confederacy | 1 + 0.5·[common enemy] + 0.3·[several peoples of one family] |
| Horse-lord rule | needs ≥ 3 HorseLords clans or nomad origin; 1 + raids won + 0.5·[rich farmers within 10 days] |
| City league | needs ≥ 3 Towns linked by trade; 1 + shared trade value + 0.5·[raids on traders] |
| Peasant republic (new) | needs freehold tenure, `Hierarchy` < 0, and marsh, coast or mountain land |
| Elective monarchy (new) | Kingdom score × [elected or council leadership custom], or a dynasty dying out |
| Order state (new) | universal militant faith + a frontier with unbelievers + holy war on |
| Soldier-slave regime (new) | rich state + `slavery of captives` + soldiers bought from far peoples |
| Tributary empire (new) | a polity conquers ≥ 3 others it cannot govern directly (beyond ~10 days' road) |

3. **Drift.** The dials move yearly from events: succession, wars, a council closing, grants turning hereditary,
   cohesion decay, boom and crisis (§4). The named type is recomputed from the dials, so a state can become something
   else without a scripted switch.

### 5.3 Data it needs (sketch)
```csharp
public sealed class Polity
{
    public int Id, Seat, Culture, Faith, ParentPolity = -1, Overlord = -1;   // Overlord: vassal or tributary of
    public string Name;                                                       // from the ruling culture's language
    public GovKind Kind;                         // label recomputed from the dials
    public Rulers Who;                           // One, Few, Many + which few (Elders, Warriors, Priests, Merchants...)
    public Legit Legitimacy;                     // weights: Lineage, Valour, Sacred, Law, Wealth
    public Succession Rule;                      // §4 table
    public Territory Structure;                  // Core, Fiefs, Grants, League, Tributaries, Mandala, Segmentary
    public Finance Money;                        // Staple, Wealth, Tolls, LandTax, Tithe, Tribute
    public Army Fighters;                        // Levy, Retinue, Knights, Militia, Riders, Hired, SlaveSoldiers, Orders
    public float Cohesion, Legitimacy01, EliteLoad;   // Ibn Khaldun, Weber, Turchin
    public int FoundedYear, RulerSince;
}
```
- Settlements get a `PolityId`; the map draws borders from it.
- Named rulers use the "notable people" layer (people-culture brief): one ruler and heir per polity, and a few great
  lords for feudal realms. This is enough for succession without simulating individuals.

---

## 6. Recommendation: what to build first

**First M4 build (★ in §2), 11 kinds plus stateless hill land:** free villages, simple chiefdom, paramount
chiefdom, war-king, feudal kingdom, temple city, commune, merchant oligarchy, city league, clan confederacy and
horse-lord confederacy.
- This covers every family except military regimes and empires. It uses only data we already have.
- They cover all seven forms already scored in `culture.md` §4.2.

**Second build:**
- elective monarchy and peasant republic
- strongman rule (signoria) and prophet state
- order state and tributary empire
- service-grant and bureaucratic monarchy
- soldier-slave regime and conquest dynasty

**Later:**
- mandala overlordship and shadow empire
- segmentary state and assembly commonwealth
- co-rule and personal union
- the boom-and-crisis (secular) cycle, once noble households are counted

**Game reference.** Crusader Kings III plays three types (feudal, clan, tribal) and also has republics, theocracies
and holy orders that can't be played. Tribal rulers can switch to feudal or clan once they have enough authority.
Our design goes further: forms come from culture and situation, and drift on their own.

## 7. Open questions for Eli

1. **Rulers as named people.** One ruler and heir per polity, plus a few great lords, enough for succession, dynasties
   and civil wars. Recommended, cheap.
2. **Stateless regions.** Keep rough hills, marshes and deep forest stateless for centuries (recommended), or let
   every place be absorbed in time?
3. **How deep can vassalage go?** King → great lord → lord (3 tiers, recommended) or unlimited.
4. **Dark forms.** Soldier-slave regimes and slave-raiding states follow the "all dark customs allowed" decision.
   Keep them, behind the same world setting as the darkest customs?
5. **Women rulers and women's councils.** Per culture's `Gender` (as decided for gender roles), including councils of
   elder women choosing chiefs (Haudenosaunee-style) where `Gender` is low.
6. **First build scope.** The 11 kinds above, or fewer to start (e.g. chiefdom, kingdom, theocracy, republic, horse-lord
   confederacy).

---

## Sources
- Sociopolitical typology (Service): https://en.wikipedia.org/wiki/Sociopolitical_typology
- Chiefdom (Carneiro's definition; Earle's staple and wealth finance): https://en.wikipedia.org/wiki/Chiefdom
- Circumscription theory: https://en.wikipedia.org/wiki/Circumscription_theory ; Carneiro, "A Theory of the Origin of
  the State" (Science, 1970); Carneiro 2012 reformulation:
  https://www.sociostudies.org/journal/articles/148694/ ; Zinkina, Korotayev & Andreev 2016 re-test:
  https://doaj.org/article/fc7810217d80479bae3392603bbcb235
- Olson, "Dictatorship, Democracy, and Development" (APSR 1993); summary: https://en.wikipedia.org/wiki/Stationary_bandit_theory
- Tilly, *Coercion, Capital, and European States*: https://en.wikipedia.org/wiki/Coercion,_Capital,_and_European_States,_AD_990%E2%80%931992
- Ibn Khaldun, asabiyya: https://en.wikipedia.org/wiki/Asabiyyah ; Darling, "Social Cohesion ('Asabiyya) and Justice"
  (CSSH 2007): https://resolve.cambridge.org/core/journals/comparative-studies-in-society-and-history/article/social-cohesion-asabiyya-and-justice-in-the-late-medieval-middle-east/3117D292647ECD6472E9C77AA294D2A2
- Barfield, *Shadow Empires* (2023) and "The Hsiung-nu Imperial Confederacy" (1981): https://press.princeton.edu/books/hardcover/9780691181639/shadow-empires
- Weber's three types of authority: https://en.wikipedia.org/wiki/Tripartite_classification_of_authority
- Polybius, anacyclosis: https://en.wikipedia.org/wiki/Anacyclosis
- Turchin & Nefedov, *Secular Cycles* (2009): https://press.princeton.edu/node/52401
- Scott, *The Art of Not Being Governed* (2009): https://asiasociety.org/sites/default/files/inline-files/JamesScott_The_Art_of_not_being_governed.pdf
- Southall, segmentary state: https://resolve.cambridge.org/core/journals/comparative-studies-in-society-and-history/article/segmentary-state-in-africa-and-asia/E7692ECB92B68E8971B1E677544711E1
- Mandala polity (Tambiah, Wolters): https://en.wikipedia.org/wiki/Mandala_(political_model)
- Icelandic Commonwealth: https://en.wikipedia.org/wiki/Icelandic_Commonwealth ; goðar: https://en.wikipedia.org/wiki/Gothi
- Venice, Serrata: https://en.wikipedia.org/wiki/Serrata_del_Maggior_Consiglio
- Novgorod Republic: https://en.wikipedia.org/wiki/Novgorod_Republic
- Italian communes and signorie: https://en.wikipedia.org/wiki/Signoria ; https://www.ancient-history-sites.com/italian/context/communes/
- Frisian freedom: https://en.wikipedia.org/wiki/Frisian_freedom ; peasant republics: https://en.wikipedia.org/wiki/Peasant_republic ;
  Dithmarschen (Urban interview): https://www.worldhistory.org/article/2579/interview-dithmarschen-republic/
- Old Swiss Confederacy: https://en.wikipedia.org/wiki/Growth_of_the_Old_Swiss_Confederacy
- Hanseatic League: https://en.wikipedia.org/wiki/Hanseatic_League ; Diet: https://en.wikipedia.org/wiki/Hanseatic_Diet
- Haudenosaunee Great Law and clan mothers: https://www.thecanadianencyclopedia.ca/en/article/iroquois ;
  https://www.ebsco.com/research-starters/politics-and-government/analysis-constitution-iroquois-nations
- Teutonic Order state: https://en.wikipedia.org/wiki/State_of_the_Teutonic_Order
- Mamluk Sultanate: https://en.wikipedia.org/wiki/Mamluk_Sultanate ; Holt, "The Mamluk Sultans" (History Today): https://www.historytoday.com/archive/mamluk-sultans-1250-1517
- Iqta and timar: https://en.wikipedia.org/wiki/Iqta%27 ; https://en.wikipedia.org/wiki/Timar
- Elective monarchy (HRE, Golden Bull; Poland): https://en.wikipedia.org/wiki/Imperial_election
- Succession: rota system https://en.wikipedia.org/wiki/Rota_system ; agnatic seniority https://en.wikipedia.org/wiki/Agnatic_seniority ;
  order of succession and tanistry https://en.wikipedia.org/wiki/Order_of_succession
- Aztec Triple Alliance (hegemonic rule): https://en.wikipedia.org/wiki/Aztec_Empire
- Crusader Kings III government types: https://acoup.blog/2022/09/23/collections-teaching-paradox-crusader-kings-iii-part-iia-rascally-vassals/
