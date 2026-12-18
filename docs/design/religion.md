# Religion (design)

> **Build status (Dec 18, 2026, first build).** Code: `Assets/Scripts/Core/Culture/Faith.cs`. **Built:** a proto-faith
> per family and folk faiths for every people (§3.1: gods kept with p = 0.6 under cognate names, re-weighted to the
> people's land and themes); natures with the Year-1 weights of §2.7, pantheon sizes, the 41 domains weighted by
> themes, land, way of life, values and memory, with affinities and clashes; gods with gender, rank, temper, form and
> names; moralising 0.15–0.45; afterlife fitted to the burial custom; creation motif; clergy; rites; sacred places;
> favour rules on the people's own burial, festivals and taboos; uniqueness among 4 candidates against other
> families' faiths within 2,500 km and one echo bundle. Effects: offerings of 2–7 % of the net harvest (replacing the
> flat 5 %), of which the shrine keeps 10–60 % as a reserve released when rations fall below 0.8 (§4.3 charity), and
> a small pull of adherents' values. A daughter people gets a local variant with p = 0.5. **Not yet:** temples and
> priesthoods as institutions, big gods, prophets, spread and conversion, syncretism, sects, holy sites and pilgrimage,
> conflict, the merged calendar and holy days, tithes, require and ban rules, and minority faiths apart from cultures.

Part of the culture/language/religion design set. Read `README.md` first. **This document owns:** what a faith
is and how it is generated; its lifecycle (folk faiths from Year 1, temples and priesthoods, prophets, spread and
conversion, syncretism, sects and schisms, decline, holy sites and pilgrimage, conflict and tolerance); and its
effects. It answers `culture.md`'s `FaithInputs` (§1) and returns what `culture.md` §8.2 asks for: a faith id, a
small yearly pull on values, custom bans and requirements, clergy-power tenets, faith similarity, and whether a
faith is folk or universal (§8). Names come from `language.md`.

**Division of labour with `culture.md`:** burial, festivals, taboos, marriage, law and leadership are **culture
customs** owned there. A faith gives them meaning and can **require, favour or ban** them (§2.6); `culture.md`
changes the customs (reason `Faith`). Religion-owned effects are only the faith's own practices: holy days and
rest cycle, holy fasts and feasts, charity, care for the sick, tithes and temple lands, pilgrimage, clergy.

**No magic:** gods are beliefs, not forces; every effect comes from what people do. **Pure fantasy:** no real
religion is a template (§2.8 guards against echoes).

---

## 0. Summary (plain language)

- **Every people starts with a folk faith** born from its values, themes (wells, horses, salt, ancestors…),
  customs, land and legends. A desert people that survived two dry years may worship a Mother Spring whose
  priestesses keep the wells; a salt-trading people may swear every oath before its dead, laid in the salt.
  Sister peoples share gods under related names.
- **A faith is a set of choices:** what the divine is (spirits, ancestors, many gods, a high god — later one god,
  two powers, or a godless cosmic law), which gods rule which parts of life, creation and afterlife, how rites
  feel, who the priests are, song or scripture, how it treats outsiders, which customs it demands or forbids.
  Coherence rules and a uniqueness test keep faiths sensible and different.
- **Faiths grow up with settlements:** temples bring priests; towns and great temples bring an organised faith
  with a seat, doctrine and tithes; bigger societies get gods who care about honesty ("big gods").
- **Change comes from people:** rare prophets arise in crises (most fizzle); faiths spread through kin, markets,
  trade, rulers and pilgrims in slow S-curves; mixed towns blend faiths; rich, far-flung faiths split into sects.
- **Effects:** holy days and fasts change work and food, charity softens famines, tithes and temple lands move
  wealth, pilgrims carry money and disease, required customs reshape families and law, and a small yearly pull
  moves values. Politics later reads theocracy, legitimacy and holy-war hooks.
- **Cheap:** a main faith, one minority and its share per settlement; one yearly update each.

### Key numbers

| Quantity | Value (design defaults) |
|---|---|
| Faiths at Year 1 | one folk faith per Year-1 culture (~100–150), derived from ~40–60 family proto-faiths (hidden where the family has ≥ 2 cultures, `culture.md` §2.7) |
| Faiths over a long game | ~800–2,000 (`ushort`), most extinct by the end |
| Per settlement | main faith, one minority + share in `SettlementCore` (`settlements.md` §9.2, 5 B); temple and calendar data here ≈ 15 B |
| Prophet movements | ~0.1 per century before towns exist, ~4–6 per century around Year 300, ~15–25 in an urbanised world (Year 600+); 70–80 % fizzle |
| First organised faiths | from ~Year 150–300 (need temples in several towns; a `GreatTemple` needs a Town of 5,000) |
| Conversion pace | minority 5 % → 50 % in ~60–150 years, → 90 % in ~1–2 more centuries |
| Schisms | a mid-size organised faith splits roughly every 100–300 years |
| Value pull | ≤ 0.005 per axis per year on adherents (`culture.md` `FaithPull`) |
| Cost | ~1–3 µs per settlement per year; calendar effects precomputed monthly, nothing daily |

---

## 1. Input: `culture.md`'s `FaithInputs`

Sent at every culture birth and on request. Axes are −1…+1 (0 = ordinary).

| `FaithInputs` field | Used for |
|---|---|
| `Origin`, `ParentFaith`, `SecondFaith`, `SecondShare` | which kind of faith to make (§3.1–3.2): proto/folk for Year-1 roots and sisters and nomad emergences, local variant or sect for splits, syncretic or majority faith for hybrids |
| `CultureId`, `Axes[16]` | all weights: `Piety` (devotion, number of rites, clergy), `Hierarchy` (ranked gods, hereditary priests, high priest), `Tightness` (strict rules, exclusiveness), `Wildness` (spirits of the wild, animism, groves), `Kinship` (ancestor cults), `Honour` (oath gods, vengeance gods), `Collective` (charity, shared rites), `Learning` (scripture, scholars), `Display` (votive wealth, feasts vs austerity), `Gender` (deity and clergy genders), `Martial`, `Commerce`, `Openness` (outlook) |
| `Primary`, `Secondary` (themes) | sacred symbols, animals and the main deities' domains (§2.2) |
| `Burial`, `ComingOfAge` (custom ids) | afterlife coherence (§2.3); initiation rites |
| `Festivals[]`, `Taboos[]` (custom ids) | the folk faith's sacred calendar and sacred prohibitions (§2.4) |
| `AfterlifeFocus`, `AncestorFocus` (≈ 0..1) | afterlife type, ancestor cult, tombs |
| `EnvClass` (desert, steppe, forest, coast, mountain, monsoon, cold, river plain) | domains, cosmology motifs, sacred-site kinds |
| `Memory[12]` (`Famine, Epidemic, Flood, Drought, HardWinter, Raided, RaidWon, Conquered, Plenty, TradeBoom, Isolation, Pioneering`), `Legends[]` | rites, deity moods, prophet triggers, myths |
| `Lifestyle` (`Sedentary`, `PastoralNomad`, `ForagerBand`) | nature of the divine, festival anchors |

Also read from `culture.md` (§8.1 there): parents and `FamilyId` (proto-faiths, §3.1), `FolkFaithId`, `Prestige`,
`Similarity(a, b)`, `Contact(c, d)`, `FestivalCalendar` (§4.2), `CultureFlip` and split/hybrid events.

---

## 2. What a faith is

### 2.1 The faith genome

| Facet | Options |
|---|---|
| **Divine nature** | Animist (spirits of places, beasts, sky), Ancestral (the lineage dead), Polytheist (a pantheon), Henotheist (one high god over lesser ones), Monotheist, Pantheist (the world itself is divine), Dualist (two opposed powers), Non-theist (an impersonal law or cycle) |
| **Pantheon** | 0–12 deities or spirit classes: 1–3 domains each (§2.2), form (human, beast, hybrid, element, abstract), gender, rank, temper (kind, stern, fickle, feared), relations (spouse, parent, twin, rival) |
| **Moral concern** `Moralising` 0..1 | do the gods care about honesty, theft, oaths and charity, or only about offerings and taboos? |
| **Cosmology** | creation motif (raised from water, shaped from a body, sung, hatched or split, climbed from below, made by a craftsman, fell from the sky, always was), world shape, end (none, renewal cycle, last battle, drying-out, drowning) |
| **Afterlife** | none, shadowland, ancestors stay near, judgement, rebirth, return to nature (water, wind, stars), hall of heroes |
| **Ritual mode** | imagistic (rare, intense: initiations, ordeals, trance), mixed, doctrinal (frequent routine) — Whitehouse's two modes of religiosity ([Modes]) |
| **Rites** | offerings, animal sacrifice, votive goods, recitation, trance, initiation, oaths, **human sacrifice**† (captives, criminals or chosen victims) |
| **Practices** (religion-owned) | rest cycle (none, or a holy day every 5th–10th day), 0–3 holy days of its own (feast, fast or rest), holy fasts (0–40 days), charity (0–10 % of surplus), care for the sick, tithe (0–10 %), pilgrimage obligation, clergy celibacy |
| **Custom rules** | requires / favours / bans on `culture.md` custom ids (§2.6) |
| **Sacred places** | kinds (§2.5) and up to 8 holy sites |
| **Clergy** | none, elders, shamans, hereditary priests, temple priests, celibate orders, scholars |
| **Head of faith** | none, local only, high priest, council, the ruler, the prophet's line |
| **Scripture** | oral, oral with trained memorisers, written canon, open revelation |
| **Outlook / pluralism** | ethnic, accommodating, proselytising, militant / pluralist, tolerant, exclusive |
| **Scope** | **folk** (culture-bound: ethnic, founded by one culture) or **universal** (anyone may join) |
| **Doctrine points** | 12 switches sects argue about (§3.8) |
| State | `Fervor` 0..1, `Institution` 0..1 (§3.3), adherents, temples, seat |

### 2.2 Gods and domains

41 domains: sky, sun, moon, stars, storm, rain, wind, sea, rivers, springs and wells, earth, harvest, herds,
horses, hunt, forest, mountains, depths (caves, mines), fire, forge, hearth, salt, death, underworld, ancestors,
birth, healing, war, oaths and law, justice, trade and roads, wisdom and words, craft, fate, dreams, night,
winter, sand, wild beasts, plenty, trickery.

**Weights** (multipliers on a domain's chance; tendencies, never rules):

| Source | Domains boosted |
|---|---|
| **Themes** (primary ×3, secondary ×2) | each theme maps to its domain(s): `Wells` → springs, `Horse` → horses, `Salt` → salt, `Oath` → oaths, `Ancestors` → ancestors, `Grain` → harvest, `Forge` → forge, depths, `Road`/`Scales` → trade, `Song`/`Word` → wisdom, `Mask` → dreams, trickery, `Serpent` → underworld, healing, `Bone` → death… (a 32-row data table) |
| **`EnvClass`** (×2) | desert → springs, sun (feared), sand, stars; steppe → sky, horses, storm; forest → forest, beasts; coast → sea, storm; mountain → mountains, depths; monsoon → rain, harvest; cold → winter, hearth, sun; river plain → rivers, harvest |
| **`Lifestyle`, axes** | sedentary → harvest, earth; pastoral → herds, sky; forager → hunt (×1.5); `Martial`, `Commerce`, `Honour`, `Wildness` > 0.3 → war; trade, oaths; oaths, justice; beasts |
| **Memory** | famine → harvest, fate; drought → rain; flood → rivers (wrathful); epidemic → healing; hard winter → hearth; raided → war; plenty → plenty; trade boom → trade; a `sky_iron` fall → stars and a sky-stone holy site |

As with Dwarf Fortress's "spheres", which list related and incompatible spheres ([DF spheres]), domains have
**affinities** (death + ancestors, rain + harvest) and **exclusions** (trickery never with justice in one god).
**Pantheon structure follows society:** `Hierarchy` > 0.3 → a ranked court; < −0.3 → a company of equals or
nameless spirits. Size by nature: animist 3–6 spirit classes; ancestral 1–3 founders + the lineage dead;
polytheist 5–12; henotheist 1 + 2–6; monotheist 1 (+0–4 servants); pantheist 0–3 personified aspects of the one world; dualist 2 (+0–4); non-theist 0.

### 2.3 Cosmology, afterlife and burial

- **Motifs follow land and themes:** water origins with `Wells`/`River`/`Sea`, drying-out tales in deserts, ice and
  darkness in the cold, sky-stone origins after a sky-iron fall, seeds for `Grain`, the world as a road for
  nomads and `Road` peoples.
- **Afterlife** weights from `AfterlifeFocus` and `AncestorFocus`: low → none, shadowland, return to nature;
  high ancestor focus → ancestors stay near; high afterlife focus → judgement (needs `Moralising` ≥ 0.5), rebirth;
  `Martial` > 0.5 adds a hall of heroes.
- **Burial is the culture's custom** and must fit the afterlife (coherence rule 4): *given to the sky* → return to
  nature (wind, stars); *given to the water* → return to the water or a river road of the dead; *sealed rock
  tombs*, *mounds*, *bones in an ancestor house*, *beneath the house floor* → ancestors near or judgement;
  *cremation* → rebirth, return, shadowland; *laid in the salt* → the dead kept as witnesses.

### 2.4 Rites, festivals and the calendar

- **Folk faiths sanctify the culture's festival customs** (`Festivals[]`): each gets a deity, a meaning and a
  name; their work and food effects stay `culture.md`'s (its pool O: first sowing, harvest home, welcoming the
  rains, herd moving, days of the dead…). No double counting.
- **Organised and revealed faiths add up to 3 holy days of their own** and may add a **rest cycle**. Anchors read
  the simulation, not a real calendar: sowing and harvest days of the settlement's `CropModel`, herd moves
  (`founding.md` §8.3), first rains, river peaks and first snow from the weather cell, midwinter and midsummer by
  day of year, a 29.5-day moon cycle from the world clock, a seeded star-rising day, and founding or prophet days.
- **Taboos** (`Taboos[]`) become sacred prohibitions with a myth; universal faiths carry their own as custom
  requirements (§2.6) when they convert others.

### 2.5 Sacred places

Kinds: spring or oasis, peak, old grove, confluence, lake, cave, island, river mouth, sky-iron fall site,
rare-material deposit (`mithril_ore`, `adamant_ore`), tomb of a founder or prophet, battle or martyr site, great
temple. A new faith takes 1–3 holy sites in its hearth that match its domains and themes (`Wells` → the great
spring); history adds more (§3.10). Max 8.

### 2.6 Custom rules (what a faith asks of its people)

A faith carries 0–6 rules on `culture.md` custom ids: **require**, **favour** (weight ×2) or **ban**. Folk faiths
mostly favour what their culture already does; real requirements and bans come with revealed, reformed and
organised faiths. Typical rules (custom names from `culture.md` §1.4): burial — ban *cremation*, require *sealed
rock tombs*; marriage — require *strict monogamy*, ban *several wives for the wealthy*; law — favour *trial by
ordeal*, require *compensation and blood-price* and ban *feud and vengeance*, favour *written code and judges*;
leadership — favour *chosen by omen or priests*; tenure — favour *temple land*; taboos — require *species X not
eaten*, *no lending at interest*, *sacred grove not cut*; festivals — require *days of the dead* or *year of
renewal*; social — favour *household shrines*, *oracles*, *sacred kingship*, ban *debt-bondage*.

`culture.md` applies rules to a culture whose members mostly hold the faith, through its custom-change step
(at most one core change per decade), so a converted people changes its ways over generations, not overnight.

### 2.7 Coherence rules

**Hard rules:**
1. Year-1 folk faiths (owner, Dec 2026: "all of them, pantheons more common"): nature drawn with weights
   polytheist (a pantheon) 0.34, animist 0.18, ancestral 0.14, henotheist 0.14, monotheist 0.07, pantheist
   (the world itself is divine) 0.05, dualist 0.05, non-theist 0.03 — each × the culture's pulls (`Moralising`,
   `Piety`, `Hierarchy`, themes); clergy ∈ {none, elders, shamans, hereditary}; oral; ethnic or accommodating;
   scope folk. A Year-1 monotheist folk faith is a people's one god of its own land and lineage, not a
   universal creed.
2. Every nature can also arise later by reform, prophecy or syncretism (§3.5, §3.7); universal monotheism and
   non-theist schools still need a reform or a prophet.
3. Written canon needs clergy in a Town and the *scribal tradition* custom (or a source faith with a canon);
   celibate orders need `Institution` ≥ 0.5; judgement afterlife needs `Moralising` ≥ 0.5; militant needs a
   proselytising or exclusive faith of a culture with `Martial` ≥ 0.3.
4. Afterlife must fit the culture's burial custom (§2.3); a custom rule may not require a custom that fails
   `culture.md`'s hard gates (no cremation requirement in treeless land).
5. Holy-day anchors must exist locally; no rest-cycle loss inside sowing and harvest windows for faiths of
   farming peoples (harvest dispensation, §4.2).

**Soft scores (summed):** nature ↔ clergy (animist ↔ shamans, ancestral ↔ elders or hereditary, non-theist ↔
scholars); `Hierarchy` ↔ ranked pantheon, hereditary clergy, high priest; `Openness` ↔ outlook and pluralism;
`Tightness` ↔ exclusiveness and number of rules; domains ↔ themes and land; ritual mode ↔ clergy; memory fit
(each strong memory counter leaves a trace: a rite, a deity mood or a rule).

### 2.8 Generation: candidates, uniqueness, echo guard

1. Draw **6 candidate faiths** from the weights (seeded).
2. Score: `0.5 × coherence + 0.35 × uniqueness + 0.15 × memory fit − echo penalty`. **Uniqueness** = 1 − the
   highest similarity to any living faith within 2,500 km outside its own family (weighted Jaccard over nature,
   domain set, afterlife, clergy, practices, custom rules, outlook).
3. **Echo guard:** a short data list of "signature bundles" (5–6 facet values each) distilled from major real
   religions and famous fictional pantheons — for example a single god + prophet founder + desert hearth +
   holy-city pilgrimage + a pork taboo, or a thunder-wielding sky father + one-eyed wisdom god + a hall of slain
   warriors. Each facet is allowed alone; a candidate matching ≥ 4 facets of a bundle gets a large penalty.
4. Keep the best; ask `language.md` for names (deities, faith, holy days, clergy titles, holy sites) in the
   founder culture's language.

---

## 3. Lifecycle

### 3.1 Year 1: proto-faiths and folk faiths

`culture.md` §2.7: "each family seeds one proto-language family and one proto-faith or folk faith". Each family
root gets a **proto-faith** (§2.8, from the root's inputs); each sister culture gets a **folk faith** derived from
it: each deity kept with p = 0.6 (names are cognates through the sister languages), domains re-weighted by the
sister's themes and land, 30 % of rites and rules re-drawn. Cousins share gods with different names and moods.
`Moralising` starts 0.15–0.45: broad supernatural punishment (spirits angered by broken taboos) came before
political complexity in Austronesia, while moralising high gods did not ([Watts]). Every Year-1 village's shrine or
temple belongs to its culture's folk faith.

### 3.2 Folk faiths follow their culture

- **Yearly drift (per faith, O(1)):** deity prominence follows the culture's life (herding gives way to farming:
  the herd god fades 1 %/yr toward the new fit); new strong memory counters leave traces.
- **Split** (`culture.md` §3.4: "faith kept; `religion.md` may roll a local sect"): a folk faith gets a local
  variant with p = 0.5 (a child folk faith, 1–2 mutations, scope folk); a universal faith gets a regional sect
  with p = 0.15 (§3.8 mechanics), otherwise kept. A new local variant becomes the daughter culture's
  `FolkFaithId`, and the daughter's settlements whose main (or minority) faith was the parent folk faith are
  relabelled to it at once (a renaming of the same worship, not a conversion).
- **Hybrid** (`culture.md` §3.5): if the parents' faiths differ and neither is exclusive, a syncretic faith
  (§3.7) weighted by shares; otherwise the larger side's faith, the other staying as the minority faith.
- **Flip** (`CultureFlip`): faith is not changed directly; conversion runs by §3.6.

### 3.3 Organisation: temples and priesthoods

```text
target = 0.10 + 0.25·min(1, villagesWithTemple/20) + 0.20·min(1, townsWithTemple/5)
       + 0.15·[a GreatTemple] + 0.15·[written canon] + 0.15·[state patronage (politics)]
Institution += 0.05 · (target − Institution)            // yearly, per faith
```

| Institution | Stage | What changes |
|---|---|---|
| < 0.3 | folk | household and village rites, shrines, elders or shamans |
| 0.3–0.6 | temple cult | priest households (`settlements.md` `Temple`, `Occ.Clergy`), regional festivals |
| ≥ 0.6 | **organised** | a seat (the `GreatTemple` town or largest temple town) and a head; fixed doctrine; ritual drifts doctrinal; tithes enforced; the sacred register frozen (`language.md` §5.4) |
| ≥ 0.75 | theocracy-capable | §4.4 |

Clergy households wanted (`ClergyWanted(s)`, read by `settlements.md` §3.1, which turns them into `Clergy` job
slots): 1 per temple village (≈ 1 per 50–100 households); in Towns and Cities 1 per 35–50 households
(≈ 2–3 %), plus 20–100 for a `GreatTemple` and more for orders and scholars, all × `culture.md`
`ClergyShareMult`. This reproduces `settlements.md` §3.1's mix (villages ~1–2 %, market towns 2–3 %, large towns
3–4 %, cities 4–6 % with great temples and orders) (design values). A temple belongs to the main faith when built
(`TempleFaith`); on conversion it is taken over (p = 0.7) or left to decay.

### 3.4 Big gods: moral concern grows with scale

```text
Moralising* = 0.15 + 0.25·S + 0.15·urbanShare + 0.15·herdShare + 0.10·aridity + 0.10·max(0, Commerce)
            + 0.05·(1 + Hierarchy)
S = clamp(log10(adherents / 5,000) / 2, 0, 1)            // 0 at 5,000 adherents, 1 at 500,000
Moralising += 0.01 · (Moralising* − Moralising) per year
```

In a global sample, moralising high gods were more likely with political complexity (strongly), with scarcer
resources and with animal husbandry ([Botero]); high gods are commoner among herders and farmers than foragers
([Peoples & Marlowe]); watchful gods are argued to let cooperation stretch to large groups of strangers
([Norenzayan]). A widely reported 2019 *Nature* study claiming moralising gods appeared only after societies
passed about a million people was later retracted after criticism of its data coding ([Whitehouse 2019],
[Beheim et al.]); it is not used for numbers.

At `Moralising` ≥ 0.6 a polytheist or henotheist high god gains the justice domain; reforms lean toward a
judgement afterlife; co-religionist strangers trust each other more (economy hook: trade affinity).

### 3.5 Prophets and reformers

```text
Town/City: p = 0.0001 × crisis × diversity × lowFervor × literacy          (per settlement per year)
Village:   p = 0.0000002 × crisis
crisis:    famine in the last 5 years (Nutrition < 0.8) ×2; epidemic ×2; conquered by another faith's rulers ×2.5;
           temple lands ≥ 25 % or a harsh lord ×1.5                   (product capped at ×6)
diversity: ≥ 2 faiths ≥ 20 % in the settlement or its market area ×1.5
lowFervor: 1 + 1.5·max(0, 0.6 − Fervor of the main faith);  literacy: scribal tradition or written canon ×1.3
```

Rates (review): with the factors averaging ~×2, ~225 Towns at Year 300 give ~0.045/yr (~4–5 per century) and
~850 Towns plus ~100,000 villages around Year 600 give ~0.2/yr (~20 per century), the targets in the key
numbers. Before the first towns (Years 1–50) only village prophets are possible: ~0.1 per century.

| Crisis | Reform package |
|---|---|
| Famine, drought | sharing law, charity ↑, holy fasts, a rain/harvest god raised or an impersonal law of measure |
| Epidemic | healing, purity rules (ban *cremation* or require it), care for the sick, an afterlife promise |
| Conquest | deliverance hope; militant or quietist (50/50); revival of old customs |
| Rich temples, inequality | elders or elected councils; ban *temple land*, *debt-bondage*; against hereditary priests |
| Many faiths side by side | universalist synthesis: proselytising, pluralist, gods merged |
| Stagnation (low fervor) | revival: intense rites, stricter rules |

**Nature at reform** (seeded): polytheist → henotheist 0.3 (`Moralising` ≥ 0.5); henotheist → monotheist 0.15
(≥ 0.6); any → dualist 0.08 (war or epidemic); any → non-theist 0.12 (only in a Town; ×1.5 with scribes or
scholars). Pantheons stay the most common kind of faith; monotheism is a real path but less common (owner, Dec 2026).

**Outcome:** a new faith (`Kind = Revealed`, universal with p = 0.7), `Fervor` 0.9, entering its home settlement
as the minority with 3–8 %. The prophet is a notable (`population.md` §13, role `Priest`); birthplace and tomb
become holy sites. A minority below 1 % for 10 years dies out (target: 70–80 % of movements fizzle).

### 3.6 Spread and conversion

Each settlement holds `(MainFaith m, MinorFaith n, MinorShare x)` (`SettlementCore.Faith`, `MinorFaith`,
`MinorFaithShare`). Yearly, in its yearly review:

**Links:** mother and daughters (kin, weight 1.0), settlements sharing its market (0.5, ≤ 6), hub and trade
partners (0.3 × trade intensity, M3, ≤ 4), pilgrim routes through it (0.2), ruler pressure `P_f` (politics).
Kin weigh most because conversion runs through networks: in the Mormon data Stark used, about 1 in 1,000 cold
contacts converted but about half of those reached through a friend or relative did ([Stark review]).

```text
Exposure E_f = Σ links w·share_f(link) / Σ w × Zeal_f
Zeal_f       = outlook (ethnic 0.1, accommodating 0.4, proselytising 1.0, militant 1.0) × (0.5 + Fervor_f)
Appeal A_f   = 0.30·Prestige_f + 0.25·Fit(f, culture) + 0.20·Benefit_f(now) + 0.25·P_f − RuleCost_f
Hold A_m     = Appeal of the main faith + 0.3·Fervor_m (+0.2 if it is the culture's own folk faith, `FolkFaithId`)
Δ            = A_f − A_m

minority f: x += clamp(0.05·x·(1−x)·Δ + 0.02·E_f·(1−x)·max(0, Δ), −0.05, +0.05)
newcomer f: enters with x = 0.02–0.05 when 0.02·E_f·max(0, Δ) ≥ 0.01 and the current minority is < 5 %
swap:       x > 0.5 → the minority becomes the main faith ("Village X turns to f")
```

**Prestige** (`Prestige_f`, the faith's own; not `culture.md`'s culture prestige) = the faith's share of the
world's cities, great temples and holy sites. **Fit** = match of its
`FaithPull` and rules with the culture's axes and customs, −0.2 × (1 − `LanguageSimilarity`) of sacred and local
language, +0.2 for a related faith, −0.4 for another culture's folk faith. **Benefit** = +0.3 for charity faiths
in famine or care faiths in epidemics. **RuleCost** = 0.1–0.4 per required custom the culture lacks or banned
custom it holds, by how central it is (e.g. banning the species that supplies ≥ 15 % of local kcal).

**Calibration:** with Δ = 0.5 a minority grows 5 % → 50 % in ~120 years and on to 90 % in ~90 more — an S-curve
of about two centuries, like the conversion curves Bulliet reconstructed from the spread of new personal names
after conquests ([Bulliet]). A zealous movement in dense kin and market networks (Δ ≈ 1) grows 3–4 %/yr at
first, near the ~40 % per decade Stark estimated for an early fast-growing faith ([Stark review]).

### 3.7 Syncretism

- **Guest gods** (faith-level): a polytheist or henotheist faith in contact with a prestigious faith adopts one
  foreign god whose domain it lacks: p = 0.01/yr per contact pair; the guest keeps its (sound-adapted) name.
- **Syncretic faith** (settlement-level): both faiths ≥ 25 % for ≥ 50 years, neither exclusive: p = 0.003/yr to
  create a merged faith with two parents (or, if one exists within 300 km, that one enters). Gods with
  overlapping domains (Jaccard ≥ 0.4) are identified, named in the higher-prestige language with the other name as
  an epithet; holy days united (≤ 3), custom rules intersected (only shared ones stay); accommodating, pluralist.

### 3.8 Sects, schisms and heresies

Organised faiths (`Institution` ≥ 0.5, ≥ 20,000 adherents), yearly:

```text
p = 0.003 × (1 + 2·(1 − Fervor)) × (1 + templeLandShare / 0.15) × (1 + farShare) × (1 + extraLanguages / 3) × crisis(1–2)
farShare = share of adherents > 15 days' walk from the seat; extraLanguages = languages beyond the first (≤ 6)
```

This follows Stark and Bainbridge's church–sect idea: as a faith grows comfortable and wealthy its tension with
the world falls, and stricter sects break away to restore it ([Church–sect]).

**When it fires:** pick a dissent centre (a Town weighted by distance from the seat × culture and language
difference × recent crisis); the region is its market area plus settlements within 5 days. Flip 1–3 of 12
**doctrine points**: who leads (hereditary / elected / none), canon (closed / open), clergy marriage, sacred or
local language in rites, rest cycle, one custom rule, temple lands (allowed / forbidden), a point of nature
(is god X divine; one god or two aspects), afterlife detail, outsiders (proselytise or not), rite style (intense /
routine), images (allowed / forbidden). The sect enters the region as the minority with 20–60 % (more near the
centre and where the language differs from the seat's), and with 2 % in linked towns. **Label:** a "heresy" if
the parent is exclusive (hostility 2–3), else a "school" (hostility 1). **Reunion:** p = 0.01/yr if ≤ 1 point
differs, neither is exclusive and the parent's fervor has recovered.

### 3.9 Decline and survivals

A faith with no settlement as main or minority is extinct (kept in history). When a settlement leaves its
culture's folk faith, the old faith's holy site is adopted by the new faith with p = 0.3 (0.6 if accommodating
or pluralist) — the sacred spring gets a new temple — and the culture keeps its festival customs unless the new
faith bans them. The faith card lists such survivals.

### 3.10 Holy sites and pilgrimage

- New sites: a prophet's birthplace and tomb, the first great temple, a martyr or battle site, where a crisis
  ended. Keep ≤ 8 (drop the least visited).
- **Pilgrims per year** to site k, computed yearly per faith over 64 km cells:
  `Σ adherents_cell × 0.002 × obligation × exp(−travelDays / 20)` (≤ 60 days' travel).
- **Effects:** ~12 d per pilgrim (lodging, food, offerings — design estimate) to the site's `Wealth`; extra food
  demand in the festival month; `Attractiveness` and `Inn` demand up; pilgrim flows count as traveller flows for
  `population.md` epidemics; traffic feeds road emergence (M3).
- A holy site held by a faith of hostility ≥ 2 raises the owner faith's `Fervor` (+0.1) and sets a holy-war
  reason (§4.4).

### 3.11 Conflict and tolerance

**Hostility** f → g (0–3, like the four levels CK3 uses between faiths — [CK3 DD24]): 0 same faith; 1 same family
or syncretic relative; 2 unrelated; +1 if f is exclusive; −1 if f is pluralist; +1 if g is a heresy of an exclusive
f; +1 after persecution or holy war (decays over 50 years); clamped 0–3.

**Tension** in a mixed settlement = max hostility × 2·min(x, 1 − x) × (1 + crisis) × (1 + 0.3·`Tightness`). At
≥ 1.2, yearly `p = 0.1 × (Tension − 1.1)` of **persecution**: the minority loses 20–50 % of its share; 30–60 % of
those people flee (`population.md` `ExtractGroup(Refugees)` → the nearest settlement within 10 days where their
faith is main, weighted by `culture.md` `RefugeeWelcome`), the rest convert; the persecuted faith's fervor +0.05,
mutual hostility +1. Unrest is a politics hook. Pluralist and tolerant pairs coexist.

---

## 4. Effects

### 4.1 On values: `FaithPull`

A per-faith vector on `culture.md`'s 16 axes, each component ≤ 0.005/yr, × `Fervor`; `culture.md` adds it to
members' `Dev` by faith share (§3.2 there).

| Faith facet | Pull |
|---|---|
| organised, high fervor, high `Moralising` | `Piety` + |
| hereditary priests, high priest, ruler as head | `Hierarchy` +; elders or elected councils → − |
| militant, hall of heroes | `Martial` + |
| trade and oath gods, no usury ban | `Commerce` +; *no lending at interest* required → − |
| proselytising, pluralist | `Openness` +; ethnic, exclusive → − |
| closed canon, doctrinal rites | `Tradition` + |
| exclusive, many rules, high `Moralising` | `Tightness` +; pluralist → − |
| written canon, scholars | `Learning` + |
| charity, shared rites | `Collective` + |
| votive wealth, feasting rites / austerity | `Display` + / − |
| ancestor cults / universal faith | `Kinship` + / − |
| animist, sacred groves | `Wildness` + |
| deity and clergy gender | `Gender` toward the clergy's side |

### 4.2 On behaviour (`population.md`, `resources.md`)

**One merged calendar (owner of the computation: this section).** Festivals, fasts and feasts come from two
owners: `culture.md` owns the culture's festival customs and their sizes (pool O: work days lost, feast food,
wedding month, the *lean-month fast*; read as `FestivalCalendar`), this document owns the faith's own holy days,
rest cycle, holy fasts and feasts. Folk faiths only give meaning to the culture's festivals and add no effect of
their own (§2.4). Once a month each settlement's calendar is built from both into five bytes
(`MonthRestShare`, `MonthFoodMult`, `MonthFastMult`, `MonthWeddingMult`, `MonthConceptionMult`, §5), so the daily
tick costs nothing and nothing is counted twice; `population.md` reads only these (its §4.1, §6.2, §7.1). Wedding
month: weddings ×1.5 in the culture's `WeddingMonth`; fast months (cultural or holy): weddings ×0.2, conceptions
×0.85; renormalised to mean 1 against `population.md`'s season tables. Rest: `MonthRestShare` is the month's
share of days off (festivals + rest cycle + holy days); `population.md` compares it with the ~50 days a year
already inside its `DayFactor`. Marriage, burial, diet and household effects come through the custom rules and
`culture.md` §4.1 — the table below lists only religion-owned practices.

| Practice | Hook (owner doc) | Effect |
|---|---|---|
| Holy fasts | `MonthFoodMult` on the daily ration, ages 15–59 (need is scaled the same, so a fast is not hunger) | ×0.75 kcal, or meat/dairy shifted to grain/pulses/fish; suspended when `Nutrition` < 0.85 |
| Holy fast months | `MonthWeddingMult`, `MonthConceptionMult` (merged with `culture.md` `FestivalMonths`) | weddings ×0.2, conceptions ×0.85 in those months |
| Holy feasts | `MonthFoodMult` | ×1.3 kcal that day from stocks; skipped in hunger |
| Rest cycle + holy rest days | `MonthRestShare` → `population.md` §7.1 `WorkerDaysPerDay` | **harvest dispensation:** no loss inside sowing and the 20-day reaping window for farming peoples |
| Charity | the temple reserve (§4.3) is released in famine: `CharityReleaseKg(s)` added to `population.md`'s ration plan when Ration < 0.85; aid to same-faith settlements within 2 days (on top of `culture.md` `KinAidShare`) | ≈ +0.03–0.08 on the ration in a famine year |
| Care for the sick | `EpidemicCareMult(s)` on epidemic deaths, by the share of adherents | ×0.9 for adherents (Stark's claim that nursing cut deaths is debated; kept small) |
| Celibate clergy | clergy adults leave the marriage pool | small |

### 4.3 On the economy

- **Tithe** (`TitheShare(s)`: folk faiths 0–3 %, temple cults 3–6 %, organised faiths 5–10 % of the net
  harvest), booked by `settlements.md` at the harvest event (hamlets pay the nearest temple village within 5 km,
  as a transfer in the month-end merge). Clergy households eat from the settlement's pantry like everyone else;
  the tithe grain is kept as the **temple reserve** `TempleStockKg`, physically in the settlement's grain stock
  (`resources.md`) but left out of `FoodStockKgGE`, like the seed reserve, up to `Charity` × a year's need; it is
  released in famine (charity, §4.2). Tithe above that cap, and the 10–30 % organised faiths send to the seat,
  goes to `Wealth` (sold) and temple building.
- **Temple lands** (`TempleLandShare` 0–0.4 per settlement): gifts add 0.2 %/yr × (1 + `Piety`)/2 ×
  `Institution`, ×3 where the culture holds the *temple land* tenure custom; rents flow to the temple. Rich
  temples lower fervor and raise schism risk (§3.8); politics may confiscate.
- **Religious houses:** faiths with celibate orders found houses in remote land with good water (`founding.md`
  §7.8 `Religious`): yearly p = 0.02 × `Institution` × adherents/100,000.
- **Pilgrim trade** (§3.10); a Town's `Fair` month (`settlements.md` `TownState`) is its main faith's chief holy
  day where it has one, else its *fair days* custom month.
- **Other hooks:** temple building priority already comes from `culture.md` `BuildBias` (temple 1 + 0.5·Piety);
  votive gold, silver and `jewellery` pile up as temple treasure (a plunder target); usury rules (credit, M3);
  trade affinity among co-religionists.

### 4.4 On politics (hooks only)

| Hook | Rule |
|---|---|
| **`ClergyPower(f)`** 0..1 (the clergy-power tenet `culture.md` adds to its `Theocracy` leaning) | 0.3·[head = high priest, council or prophet's line] + 0.2·[hereditary priests or orders] + 0.2·[favours *chosen by omen or priests*] + 0.15·[favours *temple land*] + 0.15·[written canon] |
| `TheocracyScore(settlement)` (the situation politics multiplies) | `Institution` × [seat is this Town/City with a `GreatTemple`] × min(1, templeLandShare / 0.2) × [no secular lord: `OverlordId` = −1 or `LeaderId` is a priest] |
| Priest-kings | head = ruler, or the hereditary priesthood is the ruling lineage, with `Hierarchy` ≥ 0.4 |
| `Legitimacy(ruler, polity)` | + share of subjects of the ruler's faith × Fervor; + blessing of the head of faith; − ruler of a faith hostile to the subjects'; + holy sites held (`culture.md` §4.3 weights piety as a legitimacy source) |
| `HolyWarReason(f, target)` | holy site held by a faith of hostility ≥ 2; persecution of co-religionists; militant with Fervor ≥ 0.6. Celibate orders + `Martial` ≥ 0.3 → military orders |
| `AdoptStateFaith(polity, f)` | sets ruler pressure `P_f` in all its settlements (§3.6) |

---

## 5. Data structures and cost

Engine-free C# in `Assets/Scripts/Core/Religion`.

```csharp
namespace Simulation.Religion
{
    public enum FaithKind : byte { Folk, Organised, Revealed, Sect, Syncretic }
    public enum Nature : byte { Animist, Ancestral, Polytheist, Henotheist, Monotheist, Pantheist, Dualist, NonTheist }
    public enum Clergy : byte { None, Elders, Shamans, Hereditary, TemplePriests, Orders, Scholars }
    public enum Head : byte { None, LocalOnly, HighPriest, Council, Ruler, ProphetLine }
    public enum Outlook : byte { Ethnic, Accommodating, Proselytising, Militant }
    public enum Pluralism : byte { Pluralist, Tolerant, Exclusive }
    public enum RuleKind : byte { Require, Favour, Ban }

    public struct Deity { public int NameId; public ulong Domains; public byte Form, Gender, Rank, Temper, Prominence;
                          public ushort OriginFaith; }                                  // ~24 B
    public struct HolyDay { public byte Anchor, Type, Days; public short Offset; public int NameId; }
    public struct CustomRule { public ushort CustomId; public byte Param; public RuleKind Kind; }  // culture.md custom ids

    public sealed class Faith                                                           // ~400 B + deities
    {
        public ushort Id, ParentId, SecondParentId, FamilyId, FounderCulture, SacredLanguage;
        public short BirthYear, EndYear; public int BirthSettlement, ProphetNotable, NameId, Seat;
        public FaithKind Kind; public Nature Nature; public bool Universal;
        public float Moralising, Fervor, Institution;
        public Deity[] Deities; public HolyDay[] HolyDays; public CustomRule[] Rules;   // ≤ 12, ≤ 3, ≤ 6
        public byte Creation, WorldShape, EndTimes, Afterlife, RitualMode;
        public ushort[] SanctifiedCustoms;             // founder culture's festival/taboo customs
        public byte RestCycle, FastDays, Charity, Tithe, Pilgrimage; public bool CareForSick, CelibateClergy;
        public uint SacredSiteKinds; public int[] HolySites;           // ≤ 8
        public Clergy Clergy; public Head Head; public byte Scripture; public Outlook Outlook; public Pluralism Pluralism;
        public byte[] Doctrine = new byte[12];
        public sbyte[] Pull = new sbyte[16];           // FaithPull, scaled to ≤ 0.005/yr
        public uint SymbolSeed;                        // emblem for map and card
        public int Adherents, MainSettlements, MinorSettlements, Temples;   // yearly aggregates
    }

    public sealed class ReligionState                  // SoA over settlements, ≈ 15 B each → 3 MB at 200k
    {
        // main faith, minority faith and its share live in SettlementCore (Faith, MinorFaith, MinorFaithShare:
        // settlements.md §9.2); not copied here
        public ushort[] TempleFaith;
        public byte[] TempleLandShare, Tension;
        public short[] LastConversionYear; public float[] TempleStockKg;   // temple reserve (§4.3)
        public byte[] MonthRestShare, MonthFoodMult, MonthFastMult,
                      MonthWeddingMult, MonthConceptionMult;              // merged monthly calendar (§4.2)
    }
}
```

**Cost:** spread, tension and tithe run yearly per settlement inside its yearly review (bunched in the weeks
after harvests, `settlements.md` §9.1): ~1–3 µs each (≤ 12 links) → ≤ 0.6 s CPU per game year at 200k, parallel. Calendar multipliers: monthly,
~50 ns. Faith aggregates, institution, moralising and drift: one pass a year (~2 ms). Prophets, schisms and
syncretism: yearly rolls. Pilgrimage: yearly per faith over ~2,600 land cells of 64 km (≤ ~5 M ops). A new faith:
~1 ms. Memory: ~3 MB settlement state + ~1.5 MB for 2,000 faiths.

Determinism: `Rng.For(worldSeed, Stream.Religion, settlementId or faithId, year, purpose)`; cross-settlement
changes (refugees, new faiths) go through the id-sorted merge (`settlements.md` §9.1).

---

## 6. Display

- **Religion map layer:** colour by main faith (hue by family, so sects look related), dots where the minority is
  ≥ 20 %, holy-site icons, pilgrim routes below 250 km zoom.
- **Faith card:** name, meaning, emblem; a one-line origin ("Organised non-theist faith, born Year 612 in Lejapu
  among the Linelre; universal"); gods and domains; creation and afterlife sentences; holy days and sanctified
  customs; custom rules; clergy, head, seat; holy sites; adherents and cultures; parent, sects, hostility; a
  timeline. **Settlement inspector:** faiths and shares, temple, clergy, tithe, temple lands, pilgrims, tension.
  **Chronicle:** faith born, prophet, organised, a city converts, schism, persecution, holy site lost.

---

## 7. Worked examples

These use `culture.md` §2.8's two oasis peoples; their real names come from `language.md` §8 (Iruvai →
**Linelre**, Doskel → **Sozonyu**). They live in the same great southern desert, ~500 km apart on the salt road,
in oasis villages with irrigated barley and dates (`dried_fruit`). The rules above were applied by hand.

### 7.1 Two desert peoples, two faiths

| `FaithInputs` | **Linelre** (culture.md A, "Iruvai") | **Sozonyu** (culture.md B, "Doskel") |
|---|---|---|
| Origin | split Year 352 from a matrilineal coastal people whose frontier leap reached the oasis in 131 | Year-1 camel clan; settled Year 233 on the salt road |
| Axes, themes | `Collective` +0.62, `Tightness` +0.48, `Piety` +0.35, `Display` −0.30; `Wells` + `Ancestors` | `Commerce` +0.58, `Honour` +0.50, `Openness` +0.35; `Salt` + `Oath` |
| Customs | *mother's line*, *sealed rock tombs*, *water turns drawn by lot*; assumed flavour: *lean-month fast*, *days of the dead*, *water must not be fouled* | *both lines*, *laid in the salt*, *sacred guest right*, *oath-helpers*; assumed: *herd moving*, later *fair days* |
| Afterlife / ancestor focus; memory | 0.80 / 0.55; drought and famine (legend *the Two Dry Years*, 162 and 171) | 0.45 / 0.25; raided, then trade boom |

**Folk faiths:**

| Facet | **Lijapu** — Linelre | **Tuzote** — Sozonyu |
|---|---|---|
| Nature | henotheist + ancestral | animist + ancestral witnesses |
| Gods | *Lijapu* "Mother Spring" (the parent people's sea-mother, kept at the split and re-weighted by `Wells`); *Kil* "the Burner" (sun, feared); *Keli* (storm, flash floods); the *Pular*, each lineage's dead in their rock tombs above the wells | spirits of the salt pans, wells and road; the *Kept*, the dead laid in the salt, who witness every oath |
| Moralising | 0.45: the well-dead punish water theft | 0.40: the Kept punish broken oaths |
| Afterlife | ancestors near (fits *sealed rock tombs*) | the dead linger as witnesses while their salt lasts (fits *laid in the salt*) |
| Clergy | hereditary **well-mothers** (*Linlija*), through the mother's line | none: elders and oath-helpers |
| Rites | daily water offering (doctrinal); *days of the dead* at the tombs; the *lean-month fast* now remembers the Two Dry Years | the salt-oath, tasting salt from a Kept ancestor's pan (imagistic); guest rites |
| Outlook; rules | ethnic, tolerant, folk; favour *water must not be fouled*, *temple land* | accommodating, pluralist, folk; favour *sacred guest right*, *oath-helpers* |

Same desert, already different: values, themes, customs and pasts did it.

**Linelre, Years 352–800.** Lejapu (*old spring*) becomes the oasis market town and grows on salt-road trade;
well-mothers keep temples at the six great wells (`Institution` 0.55 by 520). Year 561: the `GreatTemple` of
Lejapu (pop. ~5,200) → organised under a hereditary Council of Well-Mothers; tithe 8 % as water rents; temple
shares of the water turns reach 25 % by 600. `ClergyPower` 0.65 with `culture.md`'s theocracy leaning (0.9) →
politics may form a well-council theocracy. Year 612: drought and plague, `Fervor` 0.38, the prophet chance at its
×6 cap. The prophet **Riklepa**, a woman of a minor lineage, teaches that water belongs to no lineage: the world
is one cycle of water, with no gods to bargain with, only the Measure. Famine (sharing) + inequality (against
hereditary privilege) → nature **non-theist**. (The echo guard would penalise a candidate combining one god, a
prophet, this desert hearth, holy-city pilgrimage and a food taboo.) **Jetiti**, "the Water Path": universal,
`Moralising` 0.7 (the Measure records every cup), scholar clergy ("reckoners"), a written Ledger by 670 once the
culture has *scribal tradition*, a holy day every 10th day, charity 10 %, the dead return to the cycle as rain.
Rules: require *year of renewal* (debts forgiven every 9th year) and *water must not be fouled*, ban
*debt-bondage*, favour *written code and judges*. In famine years charity gives it Δ ≈ 0.8; it passes 50 % in Lejapu by ~665. The well-mothers convert to
keep their offices as the Council of Reckoners — with their hereditary seats.

**Sozonyu, Years 233–800.** Caravan towns on the salt road. Accommodating, Tuzote adopts guest gods: a coastal
harvest goddess (260) and Lejapu's Mother Spring (400). Year 418 at **Nangupa** (*holy ford*), where coastal
merchants (~30 %) and Sozonyu have lived side by side for 60 years: **Sozohofi**, "the Oath-Market". Each trading
people's god becomes a patron of its merchants; oaths are sworn at each market's salt pillar before oath-keepers
named by market councils; no head, no temple lands; pluralist. As caravans span many peoples, `Moralising` reaches
0.72 by 650: the Kept merge into one watcher, *Sozowa* "the oath-god", who sees every bargain between strangers.
Rules: favour *coin and weights* and *fair days*; require *compensation and blood-price*, ban *feud and
vengeance* and *slavery of captives*. The Nangupa fair becomes a pilgrimage. By 800 Sozohofi is main in ~25
settlements and the minority (15–35 %) in ~40 market towns of six cultures.

| Year 800 | **Jetiti** (from Lijapu) | **Sozohofi** (from Tuzote) |
|---|---|---|
| What the divine is | no gods; a law of water and measure | patron gods under an oath-god |
| Who leads | Council of Reckoners at Lejapu (theocracy) | nobody; each market's oath-keepers |
| Spread | universal main faith of oases and river farmers north of the desert | merchants' minority faith across many cultures |
| Economy | tithe 8 %, temple water shares 28 %, water rents | oath fees, fair and pilgrim income |
| Customs pushed | debt release every 9th year, written law, no debt-bondage | blood-price instead of feud, coin, fairs |
| `FaithPull` | `Collective` +, `Learning` +, `Tightness` + | `Commerce` +, `Openness` +, `Honour` − (oaths replace vengeance) |
| Politics hooks | theocracy; secession risk (§7.2) | merchant councils (`culture.md` city-league leaning 0.8) |

### 7.2 A schism: the Pululin Path (Year 731)

Jetiti in Year 724: `Fervor` 0.42; temple water shares 28 %; 35 % of adherents > 15 days from Lejapu; the lower
wadis speak a dialect of Linelre promoted to its own language (one extra language); famine in 726 (crisis ×1.5):

```text
p = 0.003 × (1 + 2·0.58) × (1 + 0.28/0.15) × (1 + 0.35) × (1 + 1/3) × 1.5 ≈ 0.050 per year
```

It fires in 731. The dissent centre is **Pululin** (*dawn well*), 9 days from Lejapu. Doctrine points flipped:
**who leads** (hereditary seats → reckoners elected by districts), **canon** (closed after Riklepa's own words;
the Council's additions rejected), **temple lands** (forbidden: the wells belong to the districts). The
*Pululin Path* enters 30 lower-wadi settlements as the minority with 30–60 %. Jetiti is tolerant, so the sect is
a "school" (hostility 1), not a heresy: no persecution, but the theocracy's legitimacy falls in the south. By 800
the Pululin Path is main in 34 settlements and minority in 12; politics may let the lower wadis break away.
Reunion (p = 0.01/yr) needs Lejapu to give up its hereditary seats.

---

## 8. Interfaces

### 8.1 This document provides

What `culture.md` §8.2 asks for:

| Call / data | Used by |
|---|---|
| `FaithResult Religion.Request(FaithInputs in)` → `FaithId` (proto-faith, folk faith, local variant, sect or syncretic, §3.1–3.2) | `culture.md` at every culture birth |
| `FaithPull(faithId)` → 16-axis vector, ≤ 0.005/yr per axis (§4.1) | `culture.md` `Dev` update |
| `CustomRules(faithId)` → require / favour / ban on custom ids (§2.6) | `culture.md` custom change (reason `Faith`) |
| `ClergyPower(faithId)` (§4.4) | `culture.md` `PolityLeaning` (theocracy) |
| `FaithSimilarity(a, b)` 0..1: 1 same; 0.7 sect/parent or syncretic relative; 0.4 same family; 0.1 unrelated (× 0.5 if either is exclusive) | `culture.md` assimilation `Faith` factor |
| `IsUniversal(faithId)` (folk = culture-bound) | `culture.md` |

Other users:

| Call / data | Used by |
|---|---|
| `MainFaith(s)`, `MinorFaith(s)`, `MinorShare(s)`, `Hostility(f, g)` | all, UI |
| the merged monthly calendar `MonthRestShare(s)`, `MonthFoodMult(s)`, `MonthFastMult(s)`, `MonthWeddingMult(s)`, `MonthConceptionMult(s)` (§4.2); `CharityReleaseKg(s)`, `EpidemicCareMult(s)`, `CelibateShare(s)`; pilgrim traveller flows (§3.10); persecution refugees via `ExtractGroup` | `population.md` |
| `TitheShare(s)`, `TempleLandShare(s)`, `TempleStockKg(s)` (excluded from `FoodStockKgGE`) | `settlements.md` (books the tithe), `resources.md`, economy (M3) |
| `TempleFaith(s)`, `ClergyWanted(s)`, `FairMonth(town)`, pilgrims per year, religious-house foundings | `settlements.md`, `founding.md` §7.8 |
| `TheocracyScore`, `Legitimacy`, `HolyWarReason`, `AdoptStateFaith` | politics (M4) |
| Events: `FaithBorn`, `ProphetAppeared`, `FaithOrganised`, `SettlementConverted`, `Schism`, `Syncretism`, `Persecution`, `HolySiteLost` | history log, UI |

### 8.2 This document needs

| From | What |
|---|---|
| `culture.md` | `FaithInputs` (incl. `Origin`, `ParentFaith`, `SecondFaith`); parents, `FamilyId`, `FolkFaithId`, `Prestige`, `Similarity`, `Contact(c, d)`, `FestivalCalendar`, `CultureFlip`; applying `FaithPull` (§3.2 there) and `CustomRules` (§3.7 step 9 there); `ClergyShareMult`, `RefugeeWelcome`, `BuildBias` |
| `language.md` | names (deities, faiths, holy days, titles, holy sites), `LanguageSimilarity`, `FreezeRegister` |
| `settlements.md` | `SettlementCore.Faith`, `MinorFaith`, `MinorFaithShare`; `Inst` (`Shrine`, `Temple`, `GreatTemple`), `Occ.Clergy` slots from `ClergyWanted`, market and hub links, `TownState` fair month (set from `FairMonth`), tithe booking at harvest, `Wealth`, `OverlordId`, `LeaderId`, a yearly-review step (§9.4 there) |
| `population.md` | `Nutrition`, epidemic state, notables (prophets, priests), `ExtractGroup`/`AddGroup` with faith tags on `CohortSet`, applying the monthly calendar, charity and care factors above |
| `resources.md` | diet mix and herd species (rule cost), harvest event (tithe), `sky_iron` finds |
| `founding.md` | site features for sacred places, kin links, nomad moves (holy-day anchors), `Religious` foundings |
| Weather / crops | sowing and harvest days, first rains, snow, river peaks |
| Economy (M3), politics (M4) | trade intensity on links; ruler faith and pressure; confiscation; holy-war decisions |

---

## 9. Assumptions & open questions

**Assumptions:** gods have no real power; one main and one minority faith per settlement is enough; customs stay
`culture.md`'s and faiths act on them only through custom rules and sanctification; all rates (prophet chances,
schism risk, conversion speed, tithes, land shares, pilgrim spending) are design values to tune against the
key-numbers targets; the worked examples are hand-run illustrations, not code output; the flavour customs marked
"assumed" in §7.1 are guesses where `culture.md` §2.8 does not list them.

**Open questions for the owner**
1. **Sacrifice — decided (owner, Dec 2026): human sacrifice is allowed** (†, a world setting can switch it off).
   Coherence: weighted up by high `Hierarchy`, sacred kingship, a hazard memory of famine or flood, war customs that
   take captives; weighted down by high `Moralising` and universal scope, so it tends to fade as "big gods" rise and
   can be the cause of a reform or schism. Effects: a few deaths a year per temple (more in crises and at a ruler's
   death; captives first), a motive for raids to take captives, outsiders' dread (relations penalty, hook for
   politics), and a legitimacy boost for priest-kings.
2. **Miracles:** nothing supernatural happens; "the rain came after the rites" is chronicle colour only. Agreed?
3. **Monotheism — decided (owner, Dec 2026):** all kinds of faith can exist from Year 1 (monotheist, pantheist,
   dualist, non-theist too), with pantheons the most common (§2.7).
4. **Religious violence:** persecution and refugees on by default; holy wars only once politics exists. OK?
5. **Prophets as characters:** a short life story in the chronicle for prophets and reformers?
6. **Other peoples later:** may elves or dwarves share faiths with humans, or keep each people's faiths apart?

---

## Sources

Read for this document:
- [Botero] Botero et al. (2014), "The ecology of religious beliefs", *PNAS* 111 — political complexity, scarce resources and husbandry predict moralising high gods: https://pmc.ncbi.nlm.nih.gov/articles/PMC4250141
- [Modes] Wikipedia, *Modes of religiosity* (Whitehouse's imagistic and doctrinal modes): https://en.wikipedia.org/wiki/Modes_of_religiosity
- [Stark review] S. Alexander, review of R. Stark, *The Rise of Christianity* (≈ 40 % growth per decade; conversion through networks; Mormon contact figures): https://www.astralcodexten.com/p/book-review-the-rise-of-christianity
- [Norenzayan] A. Norenzayan, *Big Gods* (Princeton University Press), publisher summary: https://press.princeton.edu/node/13297
- [Whitehouse 2019] University of Oxford news on Whitehouse et al. (2019), *Nature*: https://www.ox.ac.uk/node/1460460

Found by search and cited for well-established content (not re-read in full here):
- [Beheim et al.] Beheim et al., critique of Whitehouse et al. 2019 (the *Nature* paper was retracted in 2021): https://pure.mpg.de/pubman/item/item_3241739_7/component/file_3241750/Beheim_Corrected_PsyArXiv_2019.pdf
- [Watts] Watts et al. (2015), "Broad supernatural punishment but not moralizing high gods precede the evolution of political complexity in Austronesia", *Proc. R. Soc. B*: https://pmc.ncbi.nlm.nih.gov/articles/PMC4375858
- [Peoples & Marlowe] Peoples and Marlowe (2012), "Subsistence and the evolution of religion", *Human Nature* (HRAF summary): https://hraf.yale.edu/documents/853
- [Bulliet] *Encyclopaedia Iranica*, "Conversion" (Bulliet's name-based conversion curve): https://www.iranicaonline.org/?p=9866; a revisit of the method (Bilkent): https://repository.bilkent.edu.tr/items/ddaed62b-9959-4ae2-be7e-797b958d6767/full
- [Church–sect] Wikipedia, *Sociological classifications of religious movements* (church–sect theory and tension): https://en.wikipedia.org/wiki/Sociological_classifications_of_religious_movements
- [CK3 DD24] Paradox, *Crusader Kings III* Dev Diary 24 — fervor, religious hostility, doctrines: https://forum.paradoxplaza.com/forum/threads/dev-diary-24-fervor-religious-hostility-and-doctrine-showcase.1386925/ ; Dev Diary 20 (religion and faith): https://forum.paradoxplaza.com/forum/threads/dev-diary-20-religion-and-faith.1368714/ ; Dev Diary 21 (custom faiths, reformation): https://forum.paradoxplaza.com/forum/threads/dev-diary-21-custom-faiths-and-pagan-reformation.1372700/
- [DF spheres] Dwarf Fortress Wiki, *Sphere* and *Deity*: https://dwarffortresswiki.org/index.php/Sphere, https://dwarffortresswiki.org/Deity
