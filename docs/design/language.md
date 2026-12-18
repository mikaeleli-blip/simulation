# Language and naming (design)

> **Build status (Dec 18, 2026, first build).** Code: `Assets/Scripts/Core/Culture/Language.cs`. **Built:** the
> phoneme table (39 sounds), inventories with series and flavour weights, 15 flavours, syllable shapes, codas, vowel
> harmony, geminates, nasal + stop, the spelling rules and repairs (§2.1–§2.6); a 150-concept lexicon; compounds with
> order, link vowel, joint repair and clipping; gender endings and a collective suffix; 13 kinds of sound change;
> daughter languages and dialects (cognates by replaying the changes, so a family's names and gods sound related);
> families as in §5.1 (proto-language → a people's tongue → branch dialects; sisters; lone pockets and clans);
> distinctness of unrelated neighbours by sound flavours; the filters of §3.2–§3.3 as a built-in list (~400 real
> places, peoples, gods, famous fiction, offensive, comic and common words), real-name endings and starts, edit
> distance 1 to famous names, and the readability rules; names (§4) for places (site, theme, founder, mother village,
> nature, holy, with uniqueness within 150 km and ≥ 2 letters' difference within 30 km), people, peoples (autonyms,
> branch names), clans, settled clans' homes, gods, faiths and legends, each with its meaning. **Not yet:** the echo
> test with trigram models, the GeoNames and dictionary filters, sound change over time in living languages and the
> names they keep, borrowing and prestige, mixed languages, exonyms, rivers and regions, name stocks for notables,
> titles and family names.

Part of the culture/language/religion design set. Read `README.md` first (shared facts, units, vocabulary,
"Culture, language and religion"). **This document owns:** the procedural language of every culture (sounds,
syllables, spelling, a small lexicon and the morphology needed for names); naming of people, settlements,
cultures, faiths, deities, rivers and (later) regions and polities; the filters that keep names pure fantasy and
readable; and how languages drift, split, borrow, mix and shift, and how place names persist and wear down.
**It does not own** the culture model (`culture.md`: the 16 value axes, themes, customs, birth, drift, splits,
hybrids, assimilation) or faiths (`religion.md`). It answers `culture.md`'s `LanguageRequest` (§1) and returns
what `culture.md` §8.2 asks for (§9).

---

## 0. Summary (plain language)

- **Every culture speaks its own generated language:** a small recipe of sounds, syllable rules, an
  English-readable spelling, ~160 root words (water, river, hill, home, god, chief, sun…), a few endings (women's
  and men's names, "people of", "son of") and a word order for compounds ("White-Ford" or "Ford-White").
- **Languages sound clearly different on purpose.** Each draws two or three **sound flavours** (open, nasal,
  liquid, heavy, harmonic vowels, doubled consonants…) on a random inventory, and is re-rolled if it sounds too
  like an unrelated neighbour. **Sounds never follow climate**, so two desert peoples never sound alike by rule.
- **Pure fantasy, enforced by filters:** no real-language presets; each language is tested against statistical
  profiles of real languages; each name against real places, given names, English words, offensive words and
  well-known real name endings ("-grad", "-ville", "-sson"…).
- **Names mean something:** "Lejapu" is *old spring*; the inspector shows meaning and history. Places are named
  from their site, founder, mother village ("New X"), animals, holy things or events.
- **Languages change with their people:** sounds shift every century or so, a few core words are replaced each
  millennium, and a split culture's language splits by regular sound changes, so related peoples' names sound
  related (*Sakupus* → *Segubus*). Contact brings loanwords, prestige languages spread, and rarely two peoples
  fuse into a mixed language.
- **Place names outlive their makers:** they follow sound changes, big towns' names wear shorter, and newcomers
  keep and reshape old names, sometimes misreading them as their own words. River names are the most stubborn.
- **Cheap:** ~3 KB per language; ~200,000 settlement names at tens of microseconds each; sound changes are rare
  events that touch one language's names.

### Key numbers

| Quantity | Value (design defaults, tunable) |
|---|---|
| Languages at Year 1 | one per Year-1 culture (~100–150, `culture.md` §2.7), in ~40–60 families (one per culture family), plus up to ~40–60 hidden proto-languages |
| Languages over a long game | ~1,000–2,500 incl. dialects (≈ one per culture ever born, plus proto-languages and jargons; `ushort` ids) |
| Dialect → language | ~150–300 years after the culture split (§5.3), i.e. ~350–600 years after a group left its heartland |
| Consonants / vowel qualities | 12–24 / 3–7, plus 0–3 diphthongs |
| Lexicon seed | ~160 concepts; frequent ones 1 syllable, the rest 1–2 |
| Sound changes | ~1 per 60–120 years per language (faster for 200 years after a split) |
| Core-word replacement | ~10–14 % per millennium (isolated 4–6 %, heavy contact up to 20 %) |
| Name lengths | settlements 4–11 letters (≤ 13 with a qualifier); given names 3–9; culture/faith names ≤ 12 |
| Uniqueness | no duplicate settlement name within 150 km; ≤ 2 reuses per language world-wide; cities unique world-wide |
| Cost | name: 10–60 µs; new language: 1–5 ms; memory: ~3 KB per language, ~35 B per place name |

---

## 1. Input: `culture.md`'s `LanguageRequest`

`culture.md` (§2.3 step 6, §8.1) sends one `LanguageRequest` at every culture birth (Year-1 root or sister,
split, internal split, hybrid, nomad emergence). Axes are `sbyte` −1…+1 (0 = ordinary). How each field is used:

| `LanguageRequest` field | Used for |
|---|---|
| `CultureId`, `Origin` (`Year1Root`, `Year1`, `Split`, `InternalSplit`, `Hybrid`, `NomadEmergence`) | new proto-language, daughter (dialect), or hybrid (§5) |
| `ParentLanguage`, `SecondLanguage`, `SecondShare` | inheritance; hybrids (§5.5) |
| **`SoundSeed`** (stable per family, mutated per split) | the only input to phonology (§2) |
| `Axes[16]` | `Tradition` → slower change; `Openness` → more borrowing; `Hierarchy` → honorifics and title layers; `Display` → longer, ornate, two-element names and epithets; `Learning` → a script (written canon possible, word replacement ×0.8); `Piety` → theophoric names (deity names inside personal and place names); `Kinship` → clan names; `Martial`, `Commerce` → fort and market place names, war and trade name elements; `Gender` → whether names are gender-marked |
| `Primary`, `Secondary` (themes) | **name motifs**: the theme's concepts (`Wells` → well, spring; `Horse` → horse, rider; `Salt`, `Oath`…) get ×3 weight in place names and personal-name elements |
| `EnvClass` (desert, steppe, forest, coast, mountain, monsoon, cold, river plain), `HearthFeature` | which landscape words dominate place names and the autonym (**not** which sounds) |
| `Descent`, `Leadership`, `ComingOfAge`, `NamingTaboo` (custom ids) | naming system and titles (§4.1): father's/mother's/both/chosen line; leader titles; "adult name taken" → a second, adult name at 15; "the dead not named" → no names reused from the dead, the dead referred to by epithets |
| `FounderNotableId` | founder-based names and autonyms |
| `YearsApart` (splits: the group's mean `SepYears`) | sound changes already accumulated by the split-off speech (§5.3) |

Also read from `culture.md` when needed: `Prestige` (borrowing direction, §5.4), `FamilyId`, legends (event
names), and the culture events `CultureFlip` and contact (`Contact(c, d)`, §3.7 there) for name
adaptation and exonyms.

**Design decision:** phonology depends only on `SoundSeed`, family inheritance and the distinctness test (§3.1),
never on climate, biome or temperament. Tying sounds to the land would make every desert people sound alike,
which the owner forbids. Land, themes and history shape *what places are called*, not *how words sound*.

---

## 2. A language: what is generated

Generation follows the classic conlang word-generator pattern — sound classes, weighted syllable shapes,
rewrite rules and rejections — as in Gen, Awkwords, Lexifer and Vulgarlang ([Gorrie], [Gen help],
[Vulgarlang]); those tools offer real-language presets, we deliberately do not.

### 2.1 Sound inventory

A fixed global **phoneme table** of ~52 sounds (fits a 64-bit set), each with features (place, manner, voicing,
sonority) and 1–3 allowed spellings: stops p t k b d g (q rare); fricatives f v s z sh zh th h (kh rare);
affricates ch j ts; nasals m n ng ny; l r y w; vowels a e i o u y ae oe; diphthongs ai au ei oi ou.

**Inventory rule:** a near-universal core (m n t k l s; p 85 %, r 70 %) + 5–11 random consonants, completing
natural **series** (b usually brings d: 70 %). Vowels: a i u + one or two of e/o, 25 % an extra vowel, flavours
may add diphthongs. Each phoneme gets a **frequency weight** by shuffled rank (∝ 1/rank^0.6), so a few sounds
dominate, like Gen's "dropoff" where earlier-listed sounds are picked far more often ([Gen help]).

### 2.2 Syllables and phonotactics

| Parameter | Range |
|---|---|
| Onset | none (15 % word-initially) / C / CC (CC only obstruent + liquid, 20–30 % when allowed) |
| Coda | none (open languages) or a coda set: {n}, {n s}, {n l r}, {m n l r s}, or any non-glide; coda chance 0.2–0.55, higher word-finally |
| Syllables per word | 1–2 (clipped), 1–3 (default), 2–4 (long) |
| Stress | initial / penultimate / final (drives which vowels erode later) |
| Vowel harmony | none, or front/back harmony within a word (flavour) |
| Medial extras | geminates (-tt-, -ll-), nasal + stop (-mb-, -nd-, -ng-) by flavour |
| Hard filters | sonority must rise into the vowel and fall after it ([SSP]); no 3 consonants in a row inside a syllable; no *ji*, *wu*, identical adjacent clusters; no word-initial *ng*. Lexifer-style **cluster table**: when two consonants meet across a boundary the table says keep, assimilate (n+p → mp), or insert the link vowel ([Gorrie]) |

### 2.3 Sound flavours

Each language draws **2 flavours** (3 with 20 % chance) from ~15, with incompatible pairs excluded (e.g. *open*
with *heavy*). A flavour multiplies phoneme and shape weights; it is what a listener notices first.

| Flavour | Effect | Flavour | Effect |
|---|---|---|---|
| open | CV only, no codas | heavy | many closed syllables, large coda set |
| liquid | l r ×4, obstruent + liquid onsets | nasal | m n ng ×3, -mb- -nd- -ng- |
| sibilant | s sh z ×3–4 | fricative | f v th h ×2–3 |
| voiced | b d g z v ×2–3 | back | velars, q, w, h; o u a |
| front | ny y ch sh; i e | harmony | front/back vowel harmony |
| geminate | doubled medial consonants | diphthong | 2 diphthongs, weighted |
| long | 2–4 syllables per root | clipped | 1–2 syllables per root |
| glide | y w between vowels | | |

### 2.4 Lexicon seed

~160 **concepts**, each with a stability class (§5.2): landscape (water, river, spring, well, lake, sea, hill,
mountain, valley, wood, field, island, sand, ford, pass…), settlement (home, wall, market, harbour, camp,
shrine), qualities (old, new, big, high, low, upper, lower, colours, dry, sweet, holy…), nature (sun, moon,
star, sky, wind, storm, fire, stone, iron, salt, gold, tree, reed), animals (horse, cattle, sheep, goat, pig,
camel, deer, wolf, bear, eagle, fish), people (people, mother, father, son, daughter, ancestor, friend,
stranger, chief, lord, priest, elder, smith), spirit (god, spirit, soul, dream, oath, law, path, truth, death)
name elements (gift, peace, war, strong, wise, brave, guard, song, dawn, fate, shield) and money (weight, piece,
ring, silver, copper, share, measure, debt, count, price — `currency.md` §6.1). Each of
`culture.md`'s 32 themes maps to at least one concept (`Wells` → well, spring; `Forge` → forge, iron; `Scales`
→ scales, market…), so theme motifs always have words.

Frequent concepts (water, sun, god, home, fire, stone, horse, son…) get 1-syllable roots, others 1–2 (the
short-for-frequent tendency). **Place-type words** (ford, hill, field, spring, well, wall, harbour, home, wood,
valley, camp, river) are always 1 syllable so they work as suffixes. Roots are unique within the language.

### 2.5 Morphology for names

Just enough grammar to build meaningful names:

| Piece | Rule |
|---|---|
| **Compound order** | head-final ("white" + "ford") 60 %, head-initial 40 % |
| **Link vowel** | none (60 %) or one vowel inserted when two consonants meet in a compound |
| **Repair** | vowel + vowel at the joint → drop the first; 3 consonants → drop the middle one |
| **Gender endings** | 3 masculine and 3 feminine endings (single syllables or VC pieces), or none (25 % of languages mark no gender in names) |
| **Collective** "people of" | a suffix or the word *people* compounded ("Thakufu" = storm-people) |
| **Adherent / abstract** | suffixes for "followers of X" and "the way/teaching of X" (faith names) |
| **Kin markers** | words *son*, *daughter* (patronymics/matronymics) or a short derived prefix/suffix |
| **Diminutive** | one suffix (Little X, pet forms of names) |
| **Titles** | roots *chief*, *lord*, *priest*, *elder*; politics adds *king/realm* later |

### 2.6 Spelling for English readers

The language is stored as phonemes; the display spelling is a per-language romanisation, regenerated whenever
the pronunciation changes (no frozen historical spelling).

- Default **plain a–z**, no apostrophes, no hyphens inside a single name. Optional "diacritics" world setting
  (ä ö ë á) for owners who like them.
- /k/ is always **k** (or **c** before a, o, u only); never **c** before e, i, y. /tʃ/ is **ch**, /ʃ/ **sh**,
  /ŋ/ **ng**, /j/ **y**. A digraph (th, sh, ng…) may not also arise from two separate sounds in the same language
  (the generator re-syllabifies or blocks the cluster).
- Spelling choices that are strong real-language signatures (e.g. *cz*, *sz*, *tl* word-finally, *ij*, *dzh*,
  *q* followed by *u*) are banned; the rest are tested by the echo test (§3.1).

---

## 3. Keeping it pure fantasy and readable

### 3.1 Language level: distinct and not an echo

**Sound profile:** 48 numbers per language (phoneme-class, vowel and syllable-shape shares; word length; coda,
cluster, geminate, diphthong rates; harmony). Distance = cosine distance of standardised vectors.

| Test (when a language is created) | Rule | On failure |
|---|---|---|
| **Distinct from unrelated neighbours** | distance ≥ 0.30 to every unrelated language whose hearth is within 2,000 km | re-roll flavours, then inventory (≤ 8 tries; keep the most distant) |
| **Related but not identical** (dialects, §5.3) | distance to parent 0.03–0.08 at the split; promoted to a language at 0.12 | choose other split changes |
| **Echo test** | generate 400 sample words; score each under character-trigram models of ~40 widely spoken real languages (romanised word lists, built offline) and ~10 famous fictional languages, and under a "generic fantasy" model trained on the generator's own output; fail if a real or famous model beats the baseline for > 30 % of words | re-roll the flavour or spelling choice responsible (≤ 8 tries) |
| **Signature bundles** | a short data list of real "sound bundles" (e.g. a particular trio of sounds plus a typical name ending) | re-roll |

The trigram tables ship as a ~0.7 MB binary; parameter ranges are tuned offline so < 1 % of seeds trip the test.

### 3.2 Word level (every generated name)

| Filter | Data | Match |
|---|---|---|
| Real places | GeoNames places ≥ 1,000 people ([GeoNames], CC BY 4.0 — credit in the game's credits) | exact |
| Real given names | public given-name lists | exact |
| Real words | English dictionary (≥ 3 letters) | exact |
| Famous names | ~10,000: top given names, countries, capitals and major cities, deities and mythic figures, famous peoples, religions and their founders, titles (*khan*, *sultan*, *pharaoh*…) | **edit distance ≤ 1** (symmetric-delete index, O(length)) |
| Real name morphs | ~150 well-known real place/surname elements at the start or end of a name: *-grad*, *-gorod*, *-burg*, *-berg*, *-heim*, *-dorf*, *-ville*, *-polis*, *-stan*, *-abad*, *-pur*, *-nagar*, *-shima*, *-yama*, *-sson*, *-vich*, *-escu*, *-oglu*, *-shvili*, *Mac-*, *al-*… | prefix/suffix |
| Offensive | profanity and slur lists in English and ~10 major languages | whole name and **at element boundaries only**, not arbitrary substrings (the "Scunthorpe problem": naive substring filters reject innocent words — [Scunthorpe]); a short list of the worst slurs is also checked as raw substrings |
| Comic | small English list (*fat*, *bum*, *poo*, *pee*, *butt*…) | whole name, or as a whole element at the start/end |

All exact lists go into one Bloom filter (~0.5 M entries, 1 % false positives ≈ 0.6 MB); a false positive only
costs a re-roll.

### 3.3 Readability rules

- Lengths as in the key-numbers table; 2–3 syllables is the sweet spot for place names.
- ≤ 2 consonant letters word-initially (3 for *s* + stop + liquid), ≤ 3 medially, ≤ 2 finally; no letter three
  times in a row; ≤ 2 vowel letters in a row except declared diphthongs.
- Settlements within 30 km must differ by edit distance ≥ 2 (no *Nalim* next to *Nelim*), except deliberate pairs
  (New/Upper/Lower X).
- After a sound change (§5.2), if > 3 % of the lexicon or names break these rules, the change is rejected and
  another is drawn (keeps languages readable for centuries). A single name that the change would turn into a
  §3.2 match (a real place, word or famous name) keeps its old form as an irregular survival.

---

## 4. Naming

### 4.1 People

**Naming system** per culture, from its `Descent` custom and `Kinship` axis (re-derived when `culture.md`
changes either):

| System | From | Form (examples from §8) |
|---|---|---|
| Given + patronymic | *father's line*, `Kinship` ≤ 0.3 | *Rotur nyen Rukur* ("son of Rukur") |
| Given + matronymic | *mother's line* | *Palobe jan Riklepa* ("son of Riklepa") |
| Given + house name | *both lines* | *Nyesa Huhaza* ("of the gold-house") |
| Given + either parent's name | *chosen line* | by the person's chosen lineage |
| Given + clan name | any line with `Kinship` > 0.3, nomads | *Rukur of the Meqinufu* (eagle-clan) |
| Given + place byname or epithet | `Kinship` < −0.3 (civic) | *Selero of Lejapu*; *Rotur the smith* |

Extras from customs: *adult name taken* (coming of age) → a childhood name and an adult name; *the dead not
named* (taboo) → no ancestor-name reuse, the dead called by epithets; 15 % of cultures add teknonymy ("father of
[eldest]"). **Titles** come from the `Leadership` custom (*hereditary headman* → "chief"; *council of elders* →
"elder"; *elected* → "speaker"; *acclaimed by the riders* → "war-leader"; *chosen by omen or priests* → "seer"),
with an honorific layer when `Hierarchy` > 0.3. **Hereditary family names** appear when the culture's urban share ≥ 20 % and
`Hierarchy` ≥ 0 (towns and records freeze bynames); lords get **dynasty names** (founder or seat).

**Name stock.** Each culture has ~80 masculine and ~80 feminine given names (1–2 elements + ending, 3–9
letters), drawn with Zipf weights so some names are common; 5–10 % are replaced per generation (new coinages,
prestige loans, famous founders' names boosted). Heirs reuse an ancestor's name 30–60 % of the time by
`Tradition` (*Rukur II*; never under *the dead not named*). `Display` > 0.3 favours two-element names;
`Piety` > 0.3 puts deity names inside 10–25 % of names. **Notables** (`population.md` §13) pick from the stock at their birth year with their
`NameSeed` and store the index, so later stock changes never rename anyone.

### 4.2 Settlements

Named once, **at founding**, in the founding merge phase (sorted by settlement id, so deterministic).

**Inputs:** culture and language, site flags (`settlements.md` `Site`: River, Ford, Confluence, Coast, Hill,
Spring, Oasis…; `founding.md` raster features), `SettlementKind`, `FoundingCause`, mother settlement,
founder notable, year, `culture.md` legends and memory events within 30 km.

**Pattern:** `[qualifier] + specific + place-type word`, assembled by §2.5 rules. The place-type word comes from
the site (ford at a ford, spring at a spring or oasis, harbour on a coast, hill on high ground, wood in forest,
home/wall/field otherwise).

| Category | Base weight | Specific element | Modifiers |
|---|---|---|---|
| Site description | 35 % | colour, size, age, quality, stone, salt, water | — |
| Theme motif | 10 % | a concept of the primary or secondary theme | ×1.5 if the site fits the theme (a well for `Wells`) |
| Founder / ancestor | 20 % | founder's given name | × (1 + 0.5·`Hierarchy`) × (1 + 0.3·`Kinship`); never under *the dead not named* once the founder dies |
| Mother-derived | 15 % (daughters within 30 km) | mother's name + *new / little / upper / lower* | upper/lower only on the same river or slope |
| Nature | 10 % | animals, plants | herding cultures prefer herd animals |
| Sacred | 5 % | deity or *holy* | × (1 + 0.6·`Piety`); `Religious` foundings ×6 |
| Event | 5 % | flood, famine, battle, sky-fall | only with a `culture.md` legend or memory event within 30 km in the last 50 years |
| Function | by kind | market, salt, iron, harbour, camp, wall (fort) | `Mining`, `Salt`, `Port`, `Ford`, `NomadSettling` (clan name + *camp*/*home*); fort names × (1 + 0.4·`Martial`), market names × (1 + 0.4·`Commerce`) |

**Procedure:** draw a category, build a candidate, run the §3 filters and uniqueness (≤ 12 tries, then add a
qualifier or fall back to founder + *home*). Year 1: ~3,000 names at load (≈ 0.1 s). Nomad clans take their
founder ancestor + collective; settling clans name their winter camps by clan or site. **Uniqueness index:** a
hash set per language per 128 km tile; a check reads the tile and its 8 neighbours, a per-language world count
and a world-wide City set. **Names survive tier changes**; only conquest, religion or language shift rename
(§5.6).

### 4.3 Cultures: name, demonym, adjective, exonyms

- **Autonym** (self-name), at culture birth: theme or hearth feature + "people" (*well-people*, *storm-people*:
  40 %), "the people" root with a collective (25 %), founder/ancestor + collective (20 %), "true / first / free
  people" (15 %). Splits (`culture.md` §3.4 asks with the parent name, hearth feature, themes and founder): 50 %
  keep the parent autonym (sound-changed), 50 % a new one (*shore folk*, founder's people, *people of [new
  land]*). **Demonym and adjective** in English display are the autonym itself ("the Linelre", "Linelre
  wells"), to avoid real-language suffixes.
- **Exonym**, coined by culture A when its contact with B first passes a threshold (`culture.md` §3.7 `Contact`):
  60 % B's autonym **adapted into A's sounds** (each phoneme mapped to A's nearest, clusters repaired, A's
  spelling), 40 % a description in A's words (location, livelihood, a theme). Stored sparsely `(A, B) → NameId`.
  The map shows autonyms; the culture card lists "called X by the Y".

### 4.4 Faiths, deities, festivals, titles

Provided to `religion.md`: deity names (root or compound from the deity's domains, 2–3 syllables, in the
founding culture's language), faith names ("the way of X", "the X-followers", or the chief deity/holy place),
festival names (season or event words), clergy titles, holy-site names. **A faith keeps its founder language
for sacred terms**: converts borrow those words adapted into their own sounds (§5.4).

### 4.5 Rivers, mountains, regions

- A river reach is named by the **first culture to found a settlement within 5 km** of it ("Qo" = river, or a
  quality + *river*). Big rivers (q ≥ 200 m³/s) also get the adapted name in each major culture along them;
  the map shows the name used by the most populous culture along that stretch.
- **Rivers are sticky:** when a new culture takes over a river, it keeps the old name (adapted) with p = 0.8 for
  big rivers, 0.5 for small ones, otherwise coins its own. River names are the most durable words: about half of
  Europe's large rivers attested ~2,000 years ago still carry their ancient names in some form ([Peust]).
- Mountains, ranges, lakes, regions: same rule at lower priority, generated lazily when first labelled.
- **Polities** (hook): autonym, capital or dynasty + a realm word (*chiefdom, kingdom, republic, holy seat*,
  added to lexicons when politics needs them), or a description ("the river lands").

---

## 5. Language change

### 5.1 Year 1: families and pre-history

Language families follow `culture.md`'s Year-1 families (§2.7 there: ~12–16 core families of 2–5 sister
cultures, pocket families, one family per nomad range region; ~40–60 in all):

1. Each **family root** (`Origin = Year1Root`, hidden) gets a **proto-language** from the family's `SoundSeed`
   (full §2 generation; distinct from other families by §3.1).
2. Each **sister** culture (`Year1`) gets a daughter language with pre-history drift applied instantly at load:
   300–800 years (3–8 sound changes, 5–10 % of core words replaced) — sister peoples sound like cousins.
3. Pockets and clans that are their own family root get their own proto-language; clans sharing a range family
   get sisters of it.

Neighbouring sisters sound related; families sound unrelated; no two families sound alike.

### 5.2 Drift: sound changes and word replacement

**Sound changes.** Each language has a change clock:

```text
rate per year = 0.012                      // ≈ one change per ~80 years
              × (1 − 0.25·Tradition)               // Tradition −1…+1 → ×1.25 … ×0.75
              × contact factor (0.6 isolated … 1.4 heavy contact or many second-language speakers)
              × 1.3 for 200 years after a split (founder effect)
```

When the clock passes 1, one rule is drawn from a catalogue of ~30 natural, regular changes, weighted by how much
of the lexicon it would affect (≥ 5 %) and by naturalness, then checked for readability (§3.3). Rule kinds, as
in sound-change appliers ([SCA²], [Vulgarlang sound changes]):

lenition (p t k → b d g between vowels, b → v), palatalisation (k g t s → ch j ch sh before i/e), assimilation
(n → m before p/b), losses (final or unstressed medial vowels, h, final consonants, clusters), vowel shifts
(a → e, o → u, e → i, u → y, ai → e, fronting before i), final devoicing, s → h initially, r/l merger,
prothesis, epenthesis, rare metathesis.

Each change is recorded `(year, rule, params)` and applied to the lexicon, affixes, name stocks and **every name
currently in that language** (§5.6).

**Word replacement.** Swadesh estimated ~86 % retention of a 100-word core list per millennium, but rates vary
widely (Icelandic ~4 % replaced, a related Norwegian variety up to ~20 %), and loans inflate them
([Glottochronology]). Design: stability classes per concept (very stable: water, fire, mother; stable: sun,
stone, river; normal; unstable: colours, adjectives) giving **~12 % of core concepts per millennium**,
× 0.5–1.6 by `Tradition`, isolation and contact, × 0.8 with a script (`Learning`). A replacement is a coinage
(new root, compound or meaning shift, 60 %) or a loan from a higher-prestige contact language (40 %, if any).

### 5.3 Splits: dialect first, language later

`culture.md` §3.4: a daughter culture's speech "becomes a dialect of the parent language at once; `language.md`
decides when it is a language." On a request with `Origin = Split` or `InternalSplit`:
1. Create a **dialect** record: a copy of the parent language (lexicon, affixes, spelling, name stocks) with
   `IsDialect = true`, plus the sound changes the group's speech already made while apart: `YearsApart` × the
   normal clock rate (§5.2), rounded, at least 1 (typically 2–3 for a split after 200–300 years apart).
2. It drifts on its own clock (×1.3 for 200 years). The parent keeps drifting too.
3. It is promoted to a **language** when its distance from the parent passes 0.12 (§3.1 profile + cognate
   distance) or 300 years after the split, whichever comes first — typically 150–300 years. The chronicle notes
   "the speech of the X is now its own tongue". Mutual intelligibility (`LanguageSimilarity`, §9) falls smoothly
   throughout, so `culture.md` assimilation sees the gradient, not the label.
4. **Branches** (`culture.md` §3.4a, owner Dec 2026): a regional sub-culture's speech is a dialect that **stays a
   dialect while contact holds** (no 300-year promotion; its own clock runs at ×0.5 while its contact links are
   active, so regional dialects form a continuum that neighbours understand). It is promoted only if the branch
   is promoted to a daughter people, or its distance passes 0.12 anyway.

Shared roots remain **cognates** changed by regular rules, so related peoples' names sound related, while names
coined after the split diverge further (each side coins from its own changed lexicon). After ~1,000–1,500 years
of separate drift, resemblance fades to "experts only", as in real families.

### 5.4 Contact: borrowing, prestige and shift

**Shift** belongs to `culture.md`: a settlement speaks its main culture's language, and minorities assimilate
or flip by `culture.md` §3.5–3.6 (its rate uses `LanguageSimilarity` and `Prestige`, in line with models where
the higher-status language wins speakers — [Abrams–Strogatz]). Language-level contact effects live here:

**Borrowing**: two languages whose cultures are in contact (`culture.md` `Contact(c, d)`) accumulate borrowing
points per year ∝ contact × the prestige gap × (1 + 0.3·`Openness` of the borrower); at 1 point the
lower-prestige one takes a word, following a borrowing scale in the spirit of Thomason and
Kaufman ([Language contact]): casual contact → trade goods, titles, religious terms; intense contact → ordinary
and then basic words; long intense contact → a new phoneme, very rarely a structural feature (compound order).
Loans are adapted into the borrower's sounds and keep a foreign gloss in the etymology.

**Sacred languages:** when a faith is strongly organised (`religion.md`, institutionalisation ≥ 0.6) its
founder language's sacred vocabulary is **frozen** as a register that no longer drifts; converts borrow from it,
giving old-sounding titles and festival names.

### 5.5 Mixed languages and trade jargons

On a request with `Origin = Hybrid` (`culture.md` §3.5: two cultures both at 25–75 % for ≥ 60 years, or a
nomad elite with its farmer subjects), with `SecondShare` s:

- **Mixed language** with p = 0.3 when 0.35 ≤ s ≤ 0.65 (p = 0.1 otherwise): lexicon from the side whose
  households dominate daily life (the larger share), sounds, affixes and compound order from the other; two
  parents, its own family label.
- **Otherwise** the hybrid speaks the larger or higher-prestige side's language as a new dialect (§5.3) with
  15–30 % loans from the other side, 1–2 borrowed sounds and 1–2 extra sound changes (a heavy substrate).
- **Trade jargons:** a port or fair town where ≥ 3 languages each have ≥ 15 % of traders (economy M3) gets a
  jargon (main trade language's words, CV syllables, 5 vowels, no gender endings) used for places founded by
  mixed crews. It becomes a full language (a creole) only if a settlement is founded by such a mixed population
  with no majority.

### 5.6 Place names persist and erode

Each name stores its phonemes, current language, origin language, year coined, glosses and flags.

| Process | Rule |
|---|---|
| **Regular change** | every sound change of the speaking language is applied to all its names (Lejapu → Lejabu) |
| **Wear** | towns and cities (used most) with ≥ 3 syllables: per century p = 0.15 of syncope or compound fusion (drop a link vowel, shorten the place-type word) |
| **Language shift** | when a settlement's main culture flips (`culture.md` `CultureFlip`) to one with another language, the name is kept and adapted into the new sounds (p = 0.9) or replaced (0.1; 0.5 if conquered and renamed by politics); kept names become **opaque** |
| **Folk etymology** | opaque names: per century p = 0.10 that an element is reshaped into the nearest-sounding word of the current language (edit distance ≤ 1), gaining a new, "wrong" gloss |
| **Recomposition** | opaque names: per century p = 0.05 that the current language's place-type word is added ("Qo-river"). Peust describes exactly this layering, an old opaque core with a newer transparent head, in European river names ([Peust]) |
| **Renaming** | politics (capitals), religion (a holy city may take a sacred name, p small), or a new town founded beside an old site |

The inspector shows the chain: *Lejabu — "old spring"; coined Year 131 in the Linelre's parent tongue as Lejapu.*

---

## 6. Data structures, determinism, cost

Engine-free C# in `Assets/Scripts/Core/Language`.

```csharp
namespace Simulation.Language
{
    [Flags] public enum Flavour : ushort { Open = 1, Heavy = 2, Liquid = 4, Nasal = 8, Sibilant = 16, Fricative = 32,
        Voiced = 64, Back = 128, Front = 256, Harmony = 512, Geminate = 1024, Diphthong = 2048, Long = 4096,
        Clipped = 8192, Glide = 16384 }

    public sealed class Phonology            // ~200 B
    {
        public ulong Inventory;              // bit per global phoneme (≤ 64)
        public byte[] Weight = new byte[64]; // frequency weights
        public ulong CodaSet; public byte CodaChance, OnsetClusterChance, MinSyl, MaxSyl;
        public byte Stress;                  // Initial, Penult, Final
        public bool Harmony, Geminates, NasalClusters, HeadFinal;
        public byte LinkVowel;               // 0 = none
        public byte[] Spelling = new byte[64]; // index into the phoneme's spelling options
    }

    public sealed class Language             // ~2–3 KB
    {
        public ushort Id, ParentId, SecondParentId, FamilyId; public short BirthYear;
        public bool IsDialect; public short PromotedYear;   // §5.3
        public ushort[] Speakers;                           // culture ids using it (1 at birth; more after shifts)
        public ulong Seed; public Flavour Flavours; public Phonology Phon;
        public byte[] Lexicon; public ushort[] LexOffset;   // ~160 roots, packed phonemes (~5 each)
        public ushort[] LoanSource;                           // per concept: language it was borrowed from (0 = native)
        public byte[][] Affixes;                              // gender endings, collective, adherent, abstract, kin, diminutive
        public int NameStockM, NameStockF;                    // ids of given-name stocks
        public List<SoundChangeRecord> History;               // (year, rule, params), ~8 B each
        public float ChangeClock, BorrowClock; public bool FrozenRegister;
        public float[] Profile;                               // 48-number sound profile (§3.1)
    }

    public struct PlaceName                  // ~24 B + phonemes; stored in a NameStore (SoA)
    {
        public ushort Lang, OriginLang; public short CoinedYear;
        public int PhonOffset; public byte PhonLen;
        public ushort Gloss1, Gloss2;        // concept ids (or a person/faith ref)
        public byte Kind;                    // Settlement, River, Culture, Faith, Deity, Feature, Polity
        public byte Flags;                   // Opaque, Worn, Recomposed, FolkEtym, Renamed
        public int DisplayStringId;          // cached romanisation, rebuilt after changes
    }
}
```

**Settlement additions** (`settlements.md` §9.2): `int NameId` (4 B). **Culture:** `culture.md` already holds
`LanguageId`, `NameSeed` and `SoundSeed`; this doc keeps `AutonymId` per culture and a sparse exonym table.
**Notables:** `NameStockId`, `NameIndex`, `BynameId` alongside `NameSeed`.

**Determinism:** all draws from counter-based streams (`founding.md` §10.3): `Rng.For(worldSeed, Stream.Language,
langId, counter)` for languages and changes; `Rng.For(worldSeed, Stream.Naming, settlementId, foundedYear)` for
names. Candidate names (§4.2: up to 12, with the §3 filters) are built in parallel during the yearly review that
triggers the founding, from that seeded stream; the single-threaded, id-sorted founding merge only runs the
uniqueness check and, rarely, a fallback (~2–5 µs each), so uniqueness never depends on thread order and even a
month with 3,000 foundings costs < 15 ms of single-threaded time.

**Cost and memory**

| Work | When | Cost |
|---|---|---|
| New language (generate + distinctness + echo test) | Year 1 (~150), splits/blends (thousands per game) | 1–5 ms each |
| Settlement name | at founding (~3,000 at load; ≤ ~10,000/yr later) | 10–60 µs in parallel (≤ 12 candidates × build + Bloom + morph) + 2–5 µs in the merge (tile hash) |
| Sound change event | ~20–50/yr world-wide | lexicon + that language's names: ~1 µs per name (≤ 20 ms for a 20,000-name language) |
| Wear / folk etymology | once per century per name, staggered (1/1200 of names per month) | ~170 names/month at 200k |
| Borrowing, status | yearly per contact pair (≤ a few thousand pairs) | < 1 ms |
| Memory | 2,500 languages × 3 KB ≈ 7.5 MB; 200k place names × ~35 B ≈ 7 MB; filter data ≈ 1.5 MB | |

---

## 7. Display

- **Labels** in the place's own language; hover shows meaning and a stress hint ("LE-ja-bu"). The inspector's
  name line adds language, etymology and neighbours' exonyms.
- **Language card:** family tree, sound flavour in plain words ("soft, open syllables, many nasals"), 20 sample
  words, recent sound changes, loanwords, speakers.
- **Language map layer:** hue by family, shade by language, hatching where a minority language is ≥ 20 %.

---

## 8. Worked examples

Generated with a throw-away prototype of §2–§4 (seeded, not kept in the repo). Names that failed the §3 filters
are listed as rejected. The three languages belong to `culture.md` §2.8's worked examples, whose placeholder
names (Iruvai, Doskel, Hrunna) these replace; `religion.md` §7 uses the same peoples. Languages 1 and 2 belong to
two oasis peoples of the same great desert and sound nothing alike.

### Language 1 — *Linelre* (`culture.md`'s "Iruvai": matrilineal oasis well-keepers, themes `Wells` + `Ancestors`)

- **Flavours:** liquid + vowel harmony. **Sounds:** m n t k l s p r b d j y th ng; vowels a e i o u oe. Codas
  only n l r (chance 0.23); 1–3 syllables; head-final; no link vowel.
- **Words:** *je* water, *lun* river, *pu* spring, *lin* well, *ra* stone, *ru* home, *la* ford, *te* wall,
  *lo* valley, *kil* sun, *yunga* moon, *ro* god, *pular* spirit, *yala* chief, *elre* people, *leplan* holy,
  *leja* old, *li* new, *lija* mother, *leren* ancestor, *titi* path, *orin* law, *jan* son, *thun* daughter.
- **Endings:** masc. -be, -tha, -ta; fem. -pa, -o, -ri. **Naming system** (*mother's line*): given +
  matronymic (*Palobe jan Riklepa*). **Autonym:** *Linelre* "well-people" (theme `Wells`).

| Place | Meaning | Place | Meaning |
|---|---|---|---|
| Lejapu | old spring | Pululin | dawn well |
| Yungate | moon wall | Jelelte | white wall |
| Ratre | stone harbour | Bulo | salt valley |
| Puluno | dawn field | Liru | new home |
| Leplanla | holy ford | Plidanru | cattle home |

People — men: **Palobe** (star), **Tilita** (peace), **Lelanata** (oath), **Pulunetha** (dawn-friend),
**Dubinabe** (song); women: **Puluri** (dawn), **Riklepa** (wolf), **Selero** (bright), **Dubinri** (song),
**Leralo** (brave). Rejected: *Rinata* (one letter from a common real given name), *Dubino* (a real town;
replaced in review).

### Language 2 — *Sozonyu* (`culture.md`'s "Doskel": settled camel tribe of salt traders, themes `Salt` + `Oath`)

- **Flavours:** nasal + open. **Sounds:** m n ny ng t k p b d l s r sh v w f ch z h j; vowels a e i o u. No
  codas at all; medial -ng- -nt-; head-final; link vowel *i* (rarely needed).
- **Words:** *no* water, *zo* river, *lu* spring, *he* well, *da* stone, *va* home, *za* house, *pa* ford,
  *ka* wall, *me* sun, *pare* moon, *dungki* star, *wa* god, *zote* spirit, *here* chief, *nyu* people,
  *nangu* holy, *tu* salt, *sozo* oath, *shi* witness, *hofi* market, *mumu* road, *se* camel.
- **Endings:** masc. -e, -ma, -o; fem. -nu, -ra, -sa. **Naming system** (*both lines*): given + house name
  (*Nyesa Huhaza*, "of the gold-house"). **Autonym:** *Sozonyu* "oath-people" (theme `Oath`).

| Place | Meaning | Place | Meaning |
|---|---|---|---|
| Nangupa | holy ford | Pareva | moon home |
| Mupoka | bright wall | Ehapa | eagle ford |
| Hangulu | wolf spring | Ventika | red wall |
| Utosa | bear field | Jihiva | black home |
| Misuti | low hill | Kizasa | new field |

People — men: **Mupo** (bright), **Sozoma** (oath), **Tizima** (guard), **Dungko** (star), **Mohute**
(friend-bear); women: **Nyesa** (song), **Sunu** (brave), **Parenu** (moon), **Mehimora** (sun-war), **Sozosa**
(oath). Rejected: *Mesa* (real word), *Jomama* (comic English phrase), autonym *Hanyu* ("father's people", a
real language's name).

### Language 3 — *Thakufu* (`culture.md`'s "Hrunna": steppe horse lords, themes `Horse` + `Storm`)

- **Flavours:** heavy + geminate. **Sounds:** m n ny t k l s p r b f q g zh w th z y d; vowels a e i o u. Codas
  m n t k l s r (0.43); 1–2 syllables; head-final; link vowel *u*.
- **Words:** *nyum* water, *qo* river, *un* spring, *mum* hill, *ra* stone, *lim* home, *nak* ford, *lun* wall,
  *pus* valley, *rok* wood, *sak* sun, *nothek* moon, *thak* storm, *me* horse, *tum* god, *resar* spirit,
  *tobum* chief, *fu* people, *guk* holy, *ge* old, *neto* new, *or* black, *sut* white, *rot* oath, *nyen* son.
- **Endings:** masc. -or, -ur, -nyu; fem. -us, -in, -ek. **Naming system** (*father's line*, high `Kinship`):
  given + clan (*Rukur of the Meqinufu*, "eagle-clan"); title from *acclaimed by the riders*: "war-leader".
  **Autonym:** *Thakufu* "storm-people" (theme `Storm`).

| Place | Meaning | Place | Meaning |
|---|---|---|---|
| Nalim | tree home | Sakupus | sun valley |
| Ninak | bear ford | Nothekune | moon field |
| Thelun | dawn wall | Rarok | stone wood |
| Orulun | black wall | Gukun | holy spring |
| Tokun | sheep spring | Orunak | black ford |

People — men: **Rukur** (gold), **Nutnor** (song), **Sisur** (gift), **Rotur** (oath), **Arubonur**
(guard-star); women: **Sisek** (gift), **Zhakin** (fire), **Nothekus** (moon), **Ilfemus** (shield),
**Arenyek** (guard-bright). Rejected: *Torun* (a real city), *Torus* (English word), *Enyufat* (ends in a comic
English word). In testing, other seeds produced names ending in a well-known real "town" element and a real
title; the morph filter rejected them and the flavour was re-rolled.

### Daughter — *Thegufu* (a Thakufu branch that settled far to the south-west; shown ~400 years after the split)

Changes (2 at the split as a dialect, 2 more before it was promoted to a language): (1) intervocalic lenition
(k → g, t → d, b → v), (2) a → e, (3) o → u, (4) final devoicing. Autonym kept, sound-changed: *Thakufu* →
**Thegufu**.

| Parent | Daughter | | Parent | Daughter |
|---|---|---|---|---|
| Nalim | Nelim | | Sakupus | Segubus |
| Ninak | Ninek | | Nothekune | Nuthegune |
| Orulun | Urulun | | Rarok | Reruk |
| Tokun | Tokun (kept: *Tugun* is a real place, §3.3) | | Gukun | Gugun |
| Orunak | Urunek | | Thelun | Thelun |

People: Rukur → **Rugur**, Rotur → **Rudur**, Arubonur → **Eruvunur**, Zhakin → **Zhegin**, Nothekus →
**Nuthegus**, Arenyek → **Erenyek**. Words: *sak* → *sek* (sun), *nak* → *nek* (ford), *tobum* → *tuvum*
(chief), *qo* → *qu* (river), *neto* → *nedu* (new). A place founded after the split, "new ford", is
**Nedunek** in Thegufu where the parent would say **Netonak**: old names show the kinship clearly, new ones drift
apart. (Sample *Nelim* and *Nalim* may not stand within 30 km of each other, §3.3.)

---

## 9. Interfaces

### 9.1 This document provides

What `culture.md` §8.2 asks for:

| Call / data | Used by |
|---|---|
| `LanguageResult Lang.Request(LanguageRequest r)` → `LanguageId` (new proto-language, dialect or hybrid, §5) | `culture.md` at every culture birth |
| `CultureName(cultureId)` → name, demonym, adjective (§4.3); `Names.Exonym(observer, target)` | `culture.md` card, UI, politics |
| `Names.Person(cultureId, sex, seed)`, `Names.Place(cultureId, ctx)` — generators keyed by culture | `culture.md`, `founding.md`, `population.md` |
| `LanguageSimilarity(a, b)` 0..1: related = 0.6 × cognate similarity (share of concepts still cognate × (1 − mean normalised edit distance)) + 0.4 × (1 − profile distance); unrelated = 0.4 × (1 − profile distance), so ≤ 0.4 | `culture.md` assimilation, `religion.md` spread, politics |
| `IsDialect(lang)`, `PromotedYear(lang)` (§5.3) | `culture.md` card, chronicle |
| `Names.NameSettlement(id, ctx)`, `Names.OnCultureChanged(id, newCulture)`, `Names.Rename(id, reason)`, `Names.Display(nameId)`, `Names.Gloss(nameId)`, `Names.Etymology(nameId)` | `founding.md`, `settlements.md`, map/UI |
| `Names.PersonName(notable)`, `Names.Dynasty(notable)`, `NamingSystem(culture)` | `population.md` notables, politics |
| `Names.Faith(faith)`, `Names.Deity(lang, domains, seed)`, `Names.Festival(lang, kind)`, `Names.Title(lang, role)`, `Lang.FreezeRegister(lang)` | `religion.md` |
| `Names.Feature(featureId, kind, culture)` (rivers, mountains, regions) | map |
| `Names.Polity(style, …)`, realm/title words | politics (M4) |
| Events: `LanguageBorn`, `LanguageSplit`, `SoundChange`, `Loan`, `NameChanged` | history log |

### 9.2 This document needs

| From | What |
|---|---|
| `culture.md` | `LanguageRequest` (§1, incl. `YearsApart`); `Prestige`, `FamilyId`, legends, `Contact(c, d)`; `CultureFlip` events (all in `culture.md` §8.1) |
| `founding.md` | site features at the settlement, `SettlementKind`, `FoundingCause`, mother id, founder notable; a call to `Names.NameSettlement` for each new record (`founding.md` §11) |
| `settlements.md` | the `NameId` field in `SettlementCore` (§9.2 there); tier (wear rate), `Site` flags |
| `population.md` | notable records (`NameSeed`, sex, birth year, parents, dynasty) and the name fields `NameStockId`, `NameIndex`, `BynameId` (`population.md` §13) |
| `religion.md` | faith founder language, institutionalisation (for frozen registers) |
| Economy (M3) | traders by language at ports/fairs (jargons), trade links for borrowing |
| Politics (M4) | conquest renaming decisions |

---

## 10. Assumptions & open questions

**Assumptions:** sounds are independent of land and temperament; one culture ↔ one language at birth (several
cultures may share one after shifts); spelling always shows current pronunciation; all rates (a sound change
per ~80 years, ~12 % core replacement per millennium, dialect promotion at 0.12 or 300 years, wear and
folk-etymology chances) are design values to tune by eye; echo models and name lists are built offline from
licensed public data; the §8 samples come from a prototype, not the final generator.

**Open questions for the owner**
1. **Diacritics:** plain a–z only (default), or a few accented letters (ä ö ë á) for flavour?
2. **Map language:** every place in its own people's language (default), or optionally as one chosen culture
   calls it?
3. **Glosses:** generated names with meanings in tooltips (default), or a mode showing English meanings
   ("Old Spring")?
4. **Drift speed:** family resemblance visible for ~1,000–1,500 years. Faster or slower?
5. **Month names:** should each culture name the 12 months in its own language from its farming and festival
   year ("sowing-month")?
6. **Other peoples later:** give elves, dwarves etc. a sound bias, or keep them as random as humans so they never
   become stereotypes?

---

## Sources

Read for this document:
- [Vulgarlang] Vulgarlang, *How it works* — phonology, spelling and word steps; real-language presets: https://www.vulgarlang.com/how-it-works/
- [Gen help] M. Rosenfelder, *Gen* help — weighted categories, syllable types, dropoff, rewrite rules: https://www.zompist.com/genhelp.html
- [Gorrie] C. Gorrie, *The ultimate guide to conlang word generators* (Awkwords, Lexifer cluster tables, Logopoeist conditional phonotactics, rejections): https://colingorrie.pages.dev/articles/conlang-word-generator
- [Glottochronology] Wikipedia, *Glottochronology* — ~86 % per millennium (100-word list), Icelandic vs Riksmål, Starostin on loans: https://en.wikipedia.org/wiki/Glottochronology
- [Peust] C. Peust, river-name stability, folk etymology and recomposition, *Linguistik Online* (read in part): https://bop.unibe.ch/linguistik-online/article/download/1749/2969

Found by search and cited for well-established content (not re-read in full here):
- [Vulgarlang sound changes] Vulgarlang, *Sound changes*: https://www.vulgarlang.com/sound-changes/
- [SCA²] M. Rosenfelder, *SCA² – Sound Change Applier*: https://www.zompist.com/sca2.html
- Lingua::Awkwords (pattern-based generator): https://metacpan.org/pod/Lingua::Awkwords
- [SSP] Wikipedia, *Sonority sequencing principle*: https://en.wikipedia.org/wiki/Sonority_Sequencing_Principle
- [Language contact] Wikipedia, *Language contact*; S. G. Thomason, language contact notes (borrowing scale): https://en.wikipedia.org/wiki/Language_contact, https://websites.umich.edu/~thomason/temp/lgcont1.pdf
- Wikipedia, *Language shift*: https://en.wikipedia.org/wiki/Language_shift
- [Abrams–Strogatz] D. Abrams, S. Strogatz (2003), "Modelling the dynamics of language death", *Nature* 424: https://dmabrams.esam.northwestern.edu/pubs/Abrams%20and%20Strogatz%20-%20Modelling%20the%20dynamics%20of%20language%20death%20-%20Nature%202003.pdf
- [Scunthorpe] Wikipedia, *Scunthorpe problem*: https://en.wikipedia.org/wiki/Scunthorpe_problem
- [GeoNames] GeoNames data export (CC BY 4.0): https://geonames.org/export/

The sample languages in §8 were produced for this document by a scratch prototype of the rules; it is not in the
repo.
