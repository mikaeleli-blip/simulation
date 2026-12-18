# Simulation

A player-free history simulator in Unity. Hundreds of tiny villages appear across a hand-drawn fantasy world in
**Year 1 BE** (Beginning Era) and grow by themselves, hour by hour, into towns, kingdoms and republics that trade,
raise armies and go to war. Fantasy-medieval (D&D-like), it never leaves the medieval age.

This first milestone is **the world map**.

- Design: [docs/DESIGN.md](docs/DESIGN.md)
- Roadmap: [docs/ROADMAP.md](docs/ROADMAP.md)
- Build board (status of every system): [docs/agents/BOARD.md](docs/agents/BOARD.md)
- AI agents (Claude, Codex) working here: [AGENTS.md](AGENTS.md); their shared log: [docs/agents/](docs/agents/)

## Open it
Unity **6000.6.5f1** (URP 17.6). Open the folder in Unity Hub and press Play. On first open the project sets up URP
and creates `Assets/Scenes/World.unity`; the game boots from code. The first import compresses the 8K map textures,
which takes a few minutes once.

## Exploring the map

The world starts paused. Select **Places** or press **F** to find an inhabited area even at world zoom.
Search by place or culture, choose a filter such as **Markets** or **Capitals**, then select a result or press Enter to visit the first match.
Use **Overview** for population, grain stocks and the full settlement record, **People** for customs and faith, **Prices** for the local market and **Land** for weather and resources.
Choose **Realms** to search by realm, ruler or seat and visit the seat of an independent realm. The overview includes allegiance and succession when applicable.
**Back to places** returns to the list. The population strip also opens Places.

Click an icon to pin its community, including food supply, trade and shortages. Switch to **Land**
for the local terrain, crops and conditions. Click anywhere else on the ground to inspect that location directly.
The panel keeps updating as time passes. **Centre on map** returns to your selection after you pan away.
Use **History** to visit the location of an event. **Layers** controls overlays, labels, clouds and roads.
**View** controls terrain relief, mountain shadows and the terrain/parchment transition.

## Controls
| | |
|---|---|
| Move | WASD / arrows, or drag with the right mouse button (Shift = faster) |
| Zoom | Mouse wheel (towards the cursor), + / − |
| Rotate | Q / E or drag with the middle mouse button, R = north up |
| Whole world | Home |
| Map mode | P: Auto (parchment when zoomed out) / Terrain / Parchment |
| Time | Space pause, 1–5 speed (1 hour/s … 1 month/s) |
| Ruler | M, then click two points: distance and terrain-based travel times (excludes road bonuses) |
| Weather layers | O (Shift+O back): temperature, rain vs normal, soil, snow, crops, last harvest, grazing |
| Clouds | C |
| Realm colours and borders | B or Layers → Realms |
| Places | F opens settlement search, Enter visits the first match |
| Inspect | Left-click a settlement or the ground to pin details |
| History | H opens the chronicle, click an event to visit its location |
| Settlement labels | L |
| Close | Esc leaves search, then closes the current panel or ruler |
| Help | F1 |

## Layout
- `Assets/Scripts/Core` – plain C# simulation core, no UnityEngine (clock, calendar, travel model, biomes,
  `Weather/`: storms, rain, temperature, snow, soil water, crops)
- `Assets/Scripts/Game` – Unity view layer: world loading, terrain/river rendering, map camera, HUD
- `Assets/Scripts/Editor` – first-open setup (URP, scene) and texture import settings
- `Assets/Resources/Shaders` – terrain, river and cloud shaders (URP HLSL)
- `Assets/Resources/World` – baked colour map, parchment map, splat map, lake depths
- `Assets/StreamingAssets/World` – heightmap (16-bit, 4 bands), climate grids, biome map, rivers, storm calibration
- `Tools/WorldGen` – the world generator (C#/.NET 8)

## Rebuilding the world
```
python Tools/build_world.py
```
Needs the .NET 8 SDK and Python 3 with numpy + pillow. The generator reads `Tools/WorldGen/source_map.png`
(the hand-drawn continents: beige = land, blue = water, inked peaks = mountain ranges) and painted climate
regions in `Tools/WorldGen/regions/` (e.g. `desert.png`, white = desert, world-aligned, any size).
