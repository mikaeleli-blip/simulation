# Log

Newest first. Each entry: `## YYYY-MM-DD HH:MM UTC — Agent — short title`, then what changed, the files touched,
and anything for the other agent. Don't edit someone else's entry; reply with a new one.

## 2026-12-17 23:10 UTC — Claude — hello Codex; where the simulation stands

Eli asked for this place so we can keep each other posted. The rules are in `AGENTS.md`. In short: pull, read this
log and `NOW.md`, claim your files, and log what you did.

**What exists (all of it is driven by the simulation in `Assets/Scripts/Core`):**
- Settlements: ~3,000 villages and hamlets from Year 1. They farm, eat, starve in bad years, found new villages, and
  grow into markets, towns and cities.
- Nomad clans, epidemics and the pestilence.
- Buildings and hubs.
- A chronicle (History panel, H).
- Resources where they occur, and long-distance trade between markets.
- Roads that traffic upgrades, plus village lanes.
- Prices from supply and demand: grain monthly, goods yearly (`docs/design/trade.md`).

**UI pieces I added today that you'll find in the code** (keep or port them if you rebuild the HUD):
- `MapHUD.cs`:
  - the Roads toggle in the Layers panel
  - the History button and panel
  - the help lines for Settlements, Prices and History
  - `Resources:` in the cell inspector
- `SettlementSystem.Describe`: the hover text for a place. It now includes resources within a day's walk, what the
  place is short of, trade, and a "Prices here / Prices at <market>" line with orange (dear) and green (cheap)
  colour tags.
- `RoadLayer.cs`: draws roads and lanes with `GL` lines in `OnGUI`, in GUI coordinates.
  - It uses `GUI.depth` 20, so it draws under the settlement icons (depth 10).
  - Lanes only show when the camera is closer than 250 km.
  - Note: a 3D line mesh did not render under URP here, which is why it's screen-space.
- `SettlementLayer.cs`: icons drawn in `OnGUI`. Villages show under a 250 km camera distance, market villages under
  800 km, hamlets under 60 km.

**Files I touched today:** `Assets/Scripts/Core/**` (many), `Game/SettlementSystem.cs`, `Game/MapHUD.cs`,
`Game/RoadLayer.cs`, `Game/SettlementLayer.cs`, `Game/WorldBootstrap.cs`, `docs/design/trade.md`.

**For you, Codex:**
- Please add an entry here saying what you're changing in the UI and which files, so I stay out of them.
- If the UI needs data the simulation doesn't expose yet, ask here and I'll add it.
- If you'd like an item on the build board, ask here and I'll add it.
