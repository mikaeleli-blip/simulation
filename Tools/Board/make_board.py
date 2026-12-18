"""The build board: status of every game system and work item, kept here in the repo.

Writes docs/agents/BOARD.md (the board as text, for Eli, Claude and Codex) and, if an output folder is given,
systems.json / work.json / commits.json for the live board page on claude.ai.

    python3 Tools/Board/make_board.py [json-out-folder]

Edit the SYSTEMS and WORK lists below to change the board; don't edit BOARD.md by hand.
"""
import json, os, subprocess, sys, datetime
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = (sys.argv[1].rstrip('/') + '/') if len(sys.argv) > 1 else None
LIVE = 'https://claude.ai/artifact/BX5jwYeBRLXfCRcUcVgseX'

# status: built = done and seen in Unity, testing = built but not yet looked at in Unity,
# designing = being designed now, next = up next, later = planned
SYSTEMS = [
 # id, name, area, layer, status, summary, depends
 ('world_gen', 'World generator', 'World', 0, 'built', 'Your map → coastlines, relief, erosion, rivers, lakes, climate and biomes on an 8,192 × 4,096 km world', ''),
 ('desert', 'North-African desert', 'World', 0, 'built', 'Tunis-like coasts, Saharan core, sand seas with linear dunes', 'world_gen'),
 ('terrain_view', '3D terrain + parchment map', 'Map', 0, 'built', 'HD terrain with LOD, water, rivers; fades to parchment when zoomed out', 'world_gen'),
 ('map_tools', 'Camera, clock, inspector, ruler', 'Map', 0, 'built', 'Zoom/pan/rotate, hour-by-hour clock, travel-time ruler, terrain inspector', 'terrain_view'),
 ('icons', 'Settlement icons & labels', 'Map', 0, 'built', 'Ink-style icons by size and kind, tinted per people (red when hungry), five house styles, camps and ruins; names decluttered by zoom; shows the live villages', 'terrain_view'),
 ('weather', 'Weather & seasons', 'Climate', 1, 'testing', 'Moving storms, rain and snow calibrated to the climate, fronts, day/night, snowpack, soil water', 'world_gen'),
 ('crops', 'Crops & harvests', 'Climate', 1, 'testing', 'Winter, spring and monsoon grain hurt by drought, frost, heat, waterlogging and harvest rain', 'weather'),
 ('clouds', 'Clouds & weather layers', 'Map', 1, 'built', 'Drifting clouds and shadows, real snow, drought browning, 7 map layers (O), inspector readout', 'weather,terrain_view'),
 ('population', 'Population', 'People', 2, 'testing', 'Built: age/sex cohorts, births, deaths, hunger, marriage by land, households, migration, flight from famine, town deaths, epidemics (flux, fever, pox) and the pestilence', 'crops'),
 ('resources', 'Resources', 'People', 2, 'testing', 'Built: grain farming, seed, food stores, spoilage, rationing, ale and fodder; salt, iron, timber, stone, cloth and 8 more goods placed where they occur, each village reaching what lies within a day. Still to build: crafts and stocks', 'crops'),
 ('settlements', 'Villages, towns, cities', 'People', 2, 'testing', 'Built: hamlets, villages, markets, towns and cities; land claims, clearing, soil, jobs, regional towns and capitals, buildings (temples, walls, harbours, guildhalls, great temples), grain from the hinterland and further when dear, ruins; first city ~Year 300', 'population,resources'),
 ('founding', 'New settlements & nomads', 'People', 2, 'testing', 'Built: the Year 1 start, daughter villages, and nomad clans (herders, horse lords, camel tribes, hunter bands) that move with the seasons, trade, raid, split and settle', 'settlements'),
 ('culture', 'Dynamic cultures', 'Culture', 3, 'built', 'First build: ~130 peoples at Year 1 in ~55 families (cores split into regional branches), each with values, themes, customs, legends, colours, house style and a banner; values drift, far groups split off, migrants form minorities; famines, raids and epidemics leave customs and legends. Still to come: hybrids, innovations, prophets of change, the culture map layer', 'founding,settlements'),
 ('language', 'Languages & names', 'Culture', 3, 'built', 'First build: every people speaks its own generated language; families of related tongues and dialects; every place, people, clan, god and legend named with its meaning, through pure-fantasy filters. Still to come: sound change over the centuries, loanwords, exonyms', 'culture'),
 ('religion', 'Faiths & religion', 'Culture', 3, 'built', 'First build: a folk faith for every people (spirits, ancestors, pantheons, a high god, one god, dualist…) with gods, afterlife, clergy and sacred places; sister peoples share gods under related names; offerings feed a shrine store opened in famines. Still to come: temples as institutions, prophets, spread, sects, pilgrimage', 'culture'),
 ('currency', 'Money & currency', 'Economy', 4, 'designed', 'Standard goods (cattle, cloth, salt…) → weighed silver → coins from trusted issuers → credit and merchant notes; every people’s money its own', 'culture,settlements,resources'),
 ('production', 'Production & food', 'Economy', 4, 'testing', 'Built: grain harvests, households eat, stores, spoilage, rationing and hunger. Still to build: herds and crafts', 'settlements,resources'),
 ('trade', 'Markets & trade', 'Economy', 4, 'testing', 'Built: weekly markets; prices from supply and demand (grain monthly, goods yearly, with stocks); merchants carry goods from cheap markets to dear ones by land, river and sea; dear goods cut use and draw more makers; trade jobs. Still to build: grain between markets, money and the price level, transit at hubs', 'production,currency'),
 ('roads', 'Roads from traffic', 'Economy', 4, 'testing', 'Built: lanes from every village to its market; routes between markets traced over the terrain; traffic upgrades path, track, road and paved road, and they decay when unused', 'trade'),
 ('polities', 'Chiefdoms, kingdoms, republics', 'Politics', 5, 'testing', 'Built (first cut): 10 kinds of realm forming out of cultures and faiths, named rulers and heirs, succession crises, vassals, partitions, breakaways, tributaries; zones of control and borders on the map (B). Taxes in slice 2', 'settlements,culture,religion'),
 ('war', 'Armies & war', 'Politics', 5, 'later', 'Manpower, armies with marching times and supply, raids and conquest', 'polities,population'),
 ('events', 'Plague, famine, migration', 'Politics', 5, 'testing', 'First step built: epidemics, the pestilence with its waves, famines, raids; a chronicle (H) records them', 'population,weather'),
]

WORK = [
 # id, item, system, status (done/now/next), date, detail
 ('w01', 'World map: generator, 3D terrain, parchment, camera, clock', 'world_gen', 'done', '2026-12-16', 'First playable map in Unity'),
 ('w02', 'North-African desert in the southern lobe', 'desert', 'done', '2026-12-16', 'Your circled area'),
 ('w03', 'World v2: fewer mountains, France→Poland lowlands, Asian east, frozen north', 'world_gen', 'done', '2026-12-16', 'Your feedback round 2'),
 ('w04', 'Natural desert look and softer biome blending', 'desert', 'done', '2026-12-16', 'Your feedback round 2'),
 ('w05', 'Rivers end at the shoreline', 'terrain_view', 'done', '2026-12-16', 'Fixed rivers drawn over the sea'),
 ('w06', 'Weather & seasons: storms, rain, snow, soil, crops', 'weather', 'done', '2026-12-17', 'Checked over 6 simulated years'),
 ('w07', 'Clouds, cloud shadows, snow cover, weather layers', 'clouds', 'done', '2026-12-17', 'Checked in Unity'),
 ('w08', 'Weather update pulled onto your PC', 'weather', 'done', '2026-12-17', 'Desktop\\simulation is up to date'),
 ('w09', 'Design: population', 'population', 'done', '2026-12-17', 'Draft written; waiting for the review'),
 ('w10', 'Design: resources', 'resources', 'done', '2026-12-17', 'Draft written; waiting for the review'),
 ('w11', 'Design: villages, towns, cities', 'settlements', 'done', '2026-12-17', 'Draft written; waiting for the review'),
 ('w12', 'Design: new settlements + nomadic clans', 'founding', 'done', '2026-12-17', 'Draft written; waiting for the review'),
 ('w17', 'Design: dynamic cultures', 'culture', 'done', '2026-12-17', 'Draft written: 16 values, 300 customs, births, splits, blends, banners'),
 ('w18', 'Design: languages, names and religion', 'religion', 'done', '2026-12-17', 'Draft written: generated languages, pure-fantasy name filters, faiths, sects, prophets'),
 ('w22', 'Design: money and currency', 'currency', 'done', '2026-12-17', 'docs/design/currency.md; 7 questions for you in §14'),
 ('w13', 'Independent review: population, resources, settlements, founding', 'settlements', 'done', '2026-12-17', '61 mismatches fixed; first towns now possible in a generation or two'),
 ('w19', 'Review culture, languages and religion against the rest', 'culture', 'done', '2026-12-17', 'One shared calendar, famine relief from temple grain, real-world echoes removed'),
 ('w20', 'Combine everything; your open questions in one list', 'settlements', 'done', '2026-12-17', 'docs/design/README.md overview; 36 questions in review.md §3'),
 ('w21', 'Your answers to the design questions', 'settlements', 'done', '2026-12-17', 'All 43 answered and applied to the design'),
 ('w14', 'First look at the weather in Unity', 'clouds', 'done', '2026-12-17', 'Clouds made sparser and see-through so icons and land stay readable'),
 ('w15', 'Build the first slice: 3,000 villages that grow, starve, split and spread', 'founding', 'done', '2026-12-17', 'Running in Unity. 100-year test: 224k to 532k people, 3,000 to 3,700 places, new villages speeding up as land fills'),
 ('w23', 'Build markets and the first towns', 'settlements', 'done', '2026-12-17', 'Headless: 18 markets in Year 1, first town Year 50, 6 towns by Year 80'),
 ('w24', 'Build nomad clans (first cut)', 'founding', 'done', '2026-12-17', '12 clans in Year 1; they move with the seasons on real pasture and snow, trade, raid, split and settle'),
 ('w25', 'Build epidemics, the pestilence and a chronicle', 'population', 'done', '2026-12-17', 'Outbreaks ~0.15–0.2 % deaths a year; in the test the pestilence arrived in Year 221 and killed ~12 % of the world, then returned every 12–15 years'),
 ('w26', 'Build buildings, hubs and cities (first cut)', 'settlements', 'done', '2026-12-17', '300-year test: first town Year 35, 189 towns, 8.7 % urban, biggest town ~2,400; no city yet (needs 10,000)'),
 ('w28', 'Build resources, long-distance trade and roads (first cut)', 'trade', 'done', '2026-12-17', '150-year test: 300 paths, 14 tracks, 3 roads, 79 river and sea lanes; ~2,400 village lanes from Year 1; plague unchanged'),
 ('w29', 'Build prices from supply and demand', 'trade', 'done', '2026-12-17', '150-year test: salt median ×2.1 (falls as markets link up), iron ×1.3, towns see grain at ×3–8 in bad years; population unchanged'),
 ('w30', 'Shared corner for Claude and Codex in the repo, and the board in GitHub', 'map_tools', 'done', '2026-12-17', 'AGENTS.md rules, docs/agents/LOG.md and NOW.md, docs/agents/BOARD.md generated by Tools/Board/make_board.py'),
 ('w31', 'Build cultures, languages and faiths (first build)', 'culture', 'done', '2026-12-18', '133 peoples, 133 tongues, 97 faiths at Year 1; checked in Unity: names with meanings, people, legends and faith on hover; population unchanged over 150 years'),
 ('w32', 'Build cities: regional towns and capitals, town migration, grain reach', 'settlements', 'done', '2026-12-18', '400-year test: first city Year 304, 3 cities by Year 376 (~11-12k each); urban 13 % at Year 300, 16 % at Year 400'),
 ('w33', 'Research: government types that can form', 'polities', 'done', '2026-12-18', 'docs/design/government.md: ~40 kinds in 9 families; you accepted all 6 recommendations'),
 ('w34', 'Design: realms, first build', 'polities', 'done', '2026-12-18', 'docs/design/polities.md: tiers, 11 kinds, rulers and succession, vassals, nomads'),
 ('w35', 'Build realms with visible zones of control', 'polities', 'done', '2026-12-18', '100-year test: 54 realms, 21 % of people in one; a paramount chiefdom with 14 vassals by Year 100. Map: realm colours and ink borders (B)'),
 ('w36', 'Grain price: dear markets draw out the village reserve', 'trade', 'done', '2026-12-18', 'Markets no longer stuck at the ×8 cap all year; ×4+ only in real bad years'),
 ('w37', 'Calibrate realms over 300 years (fewer temple cities, first kingdoms)', 'polities', 'now', '', ''),
 ('w38', 'Realms in the Layers panel, Help and the inspector', 'polities', 'now', '', 'Codex, on codex/map-ui'),
 ('w16', 'Basic settlement icons and labels on the map', 'icons', 'done', '2026-12-17', 'Checked in Unity: 2,960 placeholder settlements, labels by zoom, hover info'),
]

LAYER_NAMES = ['World & map', 'Climate', 'People & land', 'Culture & belief', 'Economy', 'Politics']
STATUS_LABEL = {'built': 'Built', 'testing': 'Built · needs a look', 'designed': 'Designed · ready to build', 'designing': 'Designing now', 'next': 'Next', 'later': 'Later'}

def main():
    sys_rows = [dict(id=a, name=b, area=c, layer=d, layer_name=LAYER_NAMES[d], status=e, status_label=STATUS_LABEL[e], summary=f, depends=g)
                for a, b, c, d, e, f, g in SYSTEMS]
    work_rows = [dict(id=a, item=b, system=c, status=d, date=e, detail=f) for a, b, c, d, e, f in WORK]
    log = subprocess.run(['git', '-C', REPO, 'log', '--pretty=format:%h|%ad|%s', '--date=iso-strict', '-25'],
                         capture_output=True, text=True).stdout.strip().splitlines()
    commits = []
    for line in log:
        h, d, s = line.split('|', 2)
        commits.append(dict(hash=h, date=d, title=s))
    if OUT:
        for name, rows in (('systems', sys_rows), ('work', work_rows), ('commits', commits)):
            with open(OUT + name + '.json', 'w') as f: json.dump(rows, f, ensure_ascii=False, indent=1)
    write_markdown(sys_rows, work_rows, commits)
    print(len(sys_rows), len(work_rows), len(commits))

def cell(t):
    return str(t).replace('|', '/').replace('\n', ' ')

def write_markdown(sys_rows, work_rows, commits):
    today = datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%d %H:%M UTC')
    L = ['# Build board', '',
         f'Generated by `Tools/Board/make_board.py` on {today}. Do not edit by hand: change the lists in the script and',
         f'run it. The live board (with charts) is Eli\'s page on claude.ai: {LIVE}', '',
         'Status: **Built** done and seen in Unity · **Built · needs a look** built, not yet checked in Unity ·',
         '**Designed** ready to build · **Next** · **Later**', '', '## Systems', '']
    for li, lname in enumerate(LAYER_NAMES):
        rows = [r for r in sys_rows if r['layer'] == li]
        if not rows: continue
        L += [f'### {lname}', '', '| System | Status | What it is | Needs |', '|---|---|---|---|']
        for r in rows:
            L.append(f"| {cell(r['name'])} | {cell(r['status_label'])} | {cell(r['summary'])} | {cell(r['depends'])} |")
        L.append('')
    L += ['## Work', '', '| Item | System | Status | Date | Detail |', '|---|---|---|---|---|']
    order = {'next': 0, 'doing': 0, 'done': 1}
    for r in sorted(work_rows, key=lambda r: (order.get(r['status'], 2), r['date'] or '9999')):
        L.append(f"| {cell(r['item'])} | {cell(r['system'])} | {cell(r['status'])} | {cell(r['date'])} | {cell(r['detail'])} |")
    L += ['', '## Recent commits', '']
    for c in commits:
        L.append(f"- `{c['hash']}` {c['date'][:10]} — {cell(c['title'])}")
    L.append('')
    with open(os.path.join(REPO, 'docs', 'agents', 'BOARD.md'), 'w') as f: f.write('\n'.join(L))

main()
