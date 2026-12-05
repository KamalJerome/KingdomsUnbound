# PHASE 1 DESIGN

> **Project:** Original stylized 3D medieval kingdom-building strategy game  
> **Document purpose:** Consolidated game design and Unity/Codex implementation specification  
> **Document version:** 1.0 — working specification  
> **Updated:** 15 November 2026  
> **Primary implementation:** Unity + Unity command-line workflows + Codex  
> **Phase 1 focus:** Single-player kingdom construction, upgrades, six-resource economy, bounded 3D camera, grid placement, player/Castle progression, fortifications, land expansion, UI, save/load  
> **Status:** Contains both confirmed decisions and explicitly marked proposals. Do **not** implement proposals as approved rules without a deliberate design/configuration choice.

---

## Reading guide: what is decided, what is not

- **[CONFIRMED]** — An explicit decision or correction by the project owner, carried forward as a requirement.
- **[PROPOSED]** — A design option previously suggested, suitable as a configurable default but **not yet approved**.
- **[TBD]** — Missing or unresolved detail; do not manufacture a final rule or economy number.
- **[DEFERRED]** — Planned for a future development phase, outside the Phase 1 vertical slice.
- **[INFERRED FROM MOCKUP]** — A number or look present in generated concept art but not separately confirmed by the owner.

**Precedence:** Later direct owner instructions override earlier drafts, and explicit numerical decisions override image-generated text. Concept illustrations are art references, not executable blueprints or proof of exact tile occupancy. When a visual contradicts a written requirement, **the written requirement wins**.

The game's working concept title used earlier was *Kingdoms Unbound*; the actual product name is **[TBD]**. Use a neutral project codename in source if necessary.

---

# PART I — PRODUCT VISION AND SCOPE

## 1. Experience and guiding principles

The game is an original 3D medieval kingdom builder inspired by what is enjoyable in **Goodgame Empire**—colorful storybook medieval assets, satisfying settlement development, large military variety, defensive and siege preparation, territory, progression and social strategy—without importing its pay-to-win or punishing idle-play dynamics.

The 3D camera's desired feel is inspired by **Manor Lords**: free panning, smooth zoom, rotation and a readable elevated viewing angle. **Building placement is always grid-snapped**; there is **no free placement** despite the camera freedom.

Design principles:

1. **Reward play; never punish absence.** Buildings never automatically fall into ruins, troops must not starve or desert while the player is away, NPCs do not raid an absent player's settlement, and resources do not inexplicably disappear.
2. **Strategy rather than spending.** No purchased military advantage, paid timer skips or purchased resource/upgrade power. Initial monetization direction was a premium PC release **[PROPOSED]**, not a settled business decision.
3. **Meaningful construction.** Every new building and visual upgrade should visibly improve the lively 3D settlement and support a recognizable system.
4. **Manageable sessions.** A roughly 20–60-minute session should deliver progress, with no mandatory login streaks or required daily events.
5. **Complexity grows progressively.** Initial gameplay teaches Wood/Stone generation first, followed by Wheat→Food and Iron Ore→Iron processing.
6. **Strong visual identity.** An original, hand-painted/stylized 3D medieval-fantasy direction retaining the charm of colorful isometric illustration. Do not copy identifiable protected game assets.
7. **Separation of concerns.** Simulated economy and building rules must not depend on render framerate or the number of visible workers/characters.

## 2. Phase boundaries

### Phase 1: deliverable

- One playable kingdom settlement beginning on a **20 × 20 tile plot**.
- Starter Level 1 Castle, Level 1 walls, one Gate, four corner Towers, one Level 1 House.
- External non-buildable mountains, forests and wheat fields, terminating in thick fog and a camera boundary.
- Camera pan, zoom, orbit/rotation and adjustable tilt **[tilt limits TBD]**.
- Grid-based placement, 90° rotation, collision validation, building selection and movement.
- Buildings with levels, appearance tiers and data-defined placement/count/unlock rules.
- Wood, Stone, Wheat, Iron Ore, Food and Iron.
- Raw production, input conversion, unified storage and safe offline accumulation.
- Castle/player-level progression, building unlocks, copy caps and land expansion.
- Modular wall/Gate/corner Tower perimeter, optionally Moat after unlock.
- Construction/upgrade UI using approved visual language.
- Reliable local saves, tests, repeatable editor/CLI workflows.
- Art-compatible prefabs/placeholders with swappable meshes so final models can be imported incrementally.

**Critical distinction:** The entire asset **roster** has concept art, but that does not require every building's *complete future gameplay* to work in the first prototype. Finish a functioning economy and construction loop before introducing complex military and multiplayer systems.

### Later phases: do not accidentally scope into Phase 1

- Tactical 3D siege simulation, army compositions, flanks/waves, siege and defense equipment usage, commanders and specialized seasonal troops.
- Full battle AI, combat visuals, auto-resolve, battle reports and injuries.
- Persistent world conquest and player-vs-player castle warfare.
- Alliances, cooperative operations, competitive leagues and online player trading.
- Additional kingdoms/biomes, rotating campaigns and event chronicles.
- Global MMO infrastructure, server-authoritative online economy and anti-cheat.

The major future-game premise remains: optional PvP, permanent home-kingdom protection, no forced online activity, and no premium gameplay advantages. A future Trading Post may unlock player-to-player trading, but that networking backend is **[DEFERRED]**.

---

# PART II — VISUAL LANGUAGE, CAMERA AND WORLD

## 3. Art direction — [CONFIRMED overall approach]

The visual direction established by the concept sheets is **stylized, colorful, exaggerated medieval fantasy**, presented as isometric-friendly, hand-painted-looking 3D structures:

- Chunky readable stone blocks, thick timber beams, clear silhouettes and playful medieval proportions.
- Tier 1: basic village-like forms, thatch, light timber, fences and modest props.
- Tier 2: more solid, better-built structures with stronger framing, stone and developed roof details.
- Tier 3: more elaborate/plausibly second-storey buildings, red roof tiles, decorative trim and richer architectural detail **where appropriate**.
- The Castle and military/government buildings can use heraldic red banners, crowns and flags.
- **Houses, Tavern and Hospital must have no flags**, regardless of tier.
- Fortifications use an especially unified material progression: **reinforced wooden walls → undecorated stone → polished formidable stone**.
- The final approved Marketplace is **open-air**, dominated by a central **red-tiled gazebo**, surrounded by varied market stalls and carts, on paved ground interspersed with small green spaces; it is **not** a massive enclosed market hall.
- The Moat is deep, dark, murky and ominous, not a pleasant shallow canal.
- Watchtower is especially tall and narrow relative to its tiny ground footprint.

### Intellectual-property and originality guardrail

Goodgame Empire and Manor Lords provide high-level inspiration, not permission to lift exact icons, distinctive characters, art, trademarks, meshes, screenshots or proprietary UI. Retain the broad medieval-cartoon atmosphere, 3D freedom and camera ergonomics, while creating original models, decorative motifs, branding, illustrations and interface elements.

## 4. UI style bible — [CONFIRMED from owner-selected reference]

The specifically selected **Castle progression UI reference** establishes the whole game's interface language, not merely a one-off concept-sheet theme.

- Dark charcoal/brown-to-black backgrounds and panels.
- Maroon/burgundy cloth ribbon headers with restrained gold piping and folded ribbon ends.
- Warm golden borders, separators, indicators, chevrons and ornamental crown motifs.
- Cream/off-white fantasy serif headings and labels; gold/parchment rectangular level plaques.
- Readable parchment inset panels for lists, asset comparisons, menus and diagrams.
- Simplified gold line icons for construction categories, grids, coins/wealth, resources, research, etc.
- A warm, charming, slightly regal but not overly ornate medieval look.
- Consistent top/bottom decorative framing; informational content takes priority over ornament.
- Crisp typography, strong text contrast, a restrained information hierarchy and scalable UI.
- **No exact palette hex values or font family have yet been confirmed.** Derive candidate tokens from the approved visual reference and submit for final art-direction review; do not claim any particular hex/font is canon.

Suggested UI tokens **[PROPOSED]**: `background.deep`, `surface.dark`, `surface.parchment`, `accent.burgundy`, `accent.gold`, `text.cream`, `text.muted`, `state.valid-green`, `state.invalid-red`. Use central theme variables; avoid per-screen hardcoded colors.

Important screens/panels:

1. Main kingdom HUD: resource totals/capacities and production indicators, player level/XP, Castle level, selected-object controls.
2. Build catalog: category tabs, placement footprints, unlock conditions, costs, available/maximum copies, unavailable-state reasons.
3. Selected building panel: building name/role, level, tier, resource output or other relevant stat, upgrade costs, upgrade action, move and pause where applicable.
4. Upgrade dialog: exact before/after changes, tier appearance preview, cost, short non-exploitative duration if any.
5. Land expansion overlay: old/new perimeter, tiles gained, cost, blocked/invalid reasons, gate/moat rebuilding preview.
6. Kingdom progression: player XP requirements, current level ceiling, next Castle level/unlocks.
7. Fortification panel: wall/Gate/Tower shared level **[PROPOSED]**, gate count and moat status.
8. Research UI placeholder **[DEFERRED full tech tree]**.
9. Save/settings, tutorial highlights, construction alerts and no-pressure notifications.

### Suggested UI sample for a Lumberyard

| Field | Display |
|---|---|
| Name | Lumberyard |
| Category | Production |
| Level | `3 / 9` |
| Appearance | Tier 1 |
| Output | Wood per unit time |
| Inventory | Stored Wood / limit |
| Cost | Wood, Stone and any advanced requirements |
| Copies | Built / unlocked maximum |
| Controls | Upgrade, Move, Inspect, Pause |

A Market, Gate, House or Storehouse should display its **actual relevant statistics**, not forced production fields.

## 5. World appearance and hard boundaries — [CONFIRMED]

- Player begins within a **20 × 20 buildable kingdom** surrounded by its outer fortifications.
- Exterior scenic landscape includes **mountains, forests and wheat fields**.
- The background landscape extends beyond the perimeter walls and is primarily aesthetic/non-buildable in this phase.
- A **thick fog** forms the outer edge of the level after the geographic background.
- The camera must **never travel beyond the fog** or expose missing world geometry through zoom/orbit edge cases.
- The level background should be built with sufficient space for the future largest territory, rather than reauthoring the map on each expansion **[PROPOSED implementation approach]**.
- Landscape dressing, fog rendering, terrain heightmap, weather/lighting cycles and camera boundary coordinates remain **[TBD]**.

## 6. Camera specification

| Behavior | Requirement / suggested control |
|---|---|
| Pan | Full 2D ground-plane panning inside the permitted world; `WASD`, middle-drag **[PROPOSED controls]** |
| Orbit | Smooth rotation around a focus point / horizontal yaw, without snapping to fixed isometric quarters |
| Zoom | Smooth scroll zoom between configurable minimum and maximum distances |
| Tilt | Configurable downward pitch; avoid under-ground angles and clipping **[PROPOSED]** |
| Projection | 3D perspective camera tuned to readable strategy angle **[PROPOSED]**; orthographic is not mandated |
| Select | Raycast from cursor to selectable object or terrain/grid |
| Build mode | Move/rotate/zoom camera with active ghost preview |
| Reset/focus | Center on selected building/Castle or return to default view **[PROPOSED]** |
| Boundary | Clamp focus and account for camera frustum/zoom so the fog remains a hard edge |
| Expansion | Enlarges allowable ground-focused camera region, but never exceeds world fog limit |
| Input conflict | UI pointer interactions must not trigger terrain/build selection |

This is camera **inspiration**, not a commitment to Manor Lords' exact controls, camera code or camera UI.

---

# PART III — BUILDING CATALOG AND TIER RULES

## 7. Canonical building roster: 29 distinct types

**Level conventions:** For normal three-tier buildings the owner approved **nine levels and a visible change every three levels**: Tier 1 = Lv. 1–3, Tier 2 = Lv. 4–6, Tier 3 = Lv. 7–9. Fixed-appearance and two-tier exceptions are called out explicitly.

| ID | Category | Building / piece | Footprint / dimensions | Visual scheme | Main role | Design status |
|---|---|---|---|---|---|---|
| `castle` | Government | Castle | **10 × 10** | 3 tiers, Lv. 1–9 | Kingdom headquarters, development unlocks | **[CONFIRMED]** |
| `lumberyard` | Production | Lumberyard | **6 × 6** | 3 tiers, Lv. 1–9 | Wood | **[CONFIRMED]** |
| `quarry` | Production | Quarry | **6 × 6** | 3 tiers, Lv. 1–9 | Stone | **[CONFIRMED]** |
| `farm` | Production | Farm | **6 × 6** | 3 tiers, Lv. 1–9 | Wheat | **[CONFIRMED]** |
| `mine` | Production | Mine | **6 × 6** | 3 tiers, Lv. 1–9 | Iron Ore | **[CONFIRMED]** |
| `foundry` | Processing / Consumables | Foundry | **6 × 6** | 3 tiers, Lv. 1–9 | Iron Ore → Iron | **[CONFIRMED]** |
| `bakery` | Processing / Consumables | Bakery | **6 × 6** | 3 tiers, Lv. 1–9 | Wheat → Food | **[CONFIRMED]** |
| `barracks` | Military | Barracks | **10 × 8** | 3 tiers, Lv. 1–9 | Infantry recruitment/training | **[CONFIRMED]** |
| `stables` | Military | Stables | **10 × 8** | 3 tiers, Lv. 1–9 | Horses/cavalry recruitment | **[CONFIRMED]** |
| `workshop` | Engineering | Workshop | **8 × 8** | 3 tiers, Lv. 1–9 | Defense tools | **[CONFIRMED]** |
| `armory` | Engineering | Armory | **8 × 8** | 3 tiers, Lv. 1–9 | Siege tools and equipment | **[CONFIRMED]** |
| `wall_segment` | Defense | Wall segment | **2 units thick**; length modular **[PROPOSED: 2]** | 3 tiers, Lv. 1–9 | Continuous perimeter; no corner towers in wall meshes | **[CONFIRMED thickness/style]** |
| `gate` | Defense | Gate | Replaces a wall module; no standalone footprint | 3 tiers, Lv. 1–9 | Entry through perimeter | **[CONFIRMED]** |
| `corner_tower` | Defense | Corner Tower | **3 × 3** | 3 tiers, Lv. 1–9 | Dedicated 90° fortification corners | **[CONFIRMED]** |
| `moat` | Defense | Moat | **3 units wide around whole perimeter** | Fixed, no levels | Deep murky defensive water | **[CONFIRMED]** |
| `watchtower` | Defense | Watchtower | **3 × 3**, super-tall | 3 tiers, Lv. 1–9 | Surveillance/lookout | **[CONFIRMED]** |
| `storehouse` | Economy | Storehouse | **5 × 7** | 3 tiers, Lv. 1–9 | Adds resource storage; second storey at Tier 3 | **[CONFIRMED]** |
| `marketplace` | Economy | Marketplace | **8 × 8** | Has levels, **unchanged appearance** | Local commerce; open-air gazebo/stalls | **[CONFIRMED]** |
| `treasury` | Economy | Treasury | **7 × 7** | **2 visual tiers**, Tier 1 already polished | Wealth/economic protection role **[TBD mechanics]** | **[CONFIRMED art/footprint]** |
| `trading_post` | Economy | Trading Post | **8 × 8 [INFERRED FROM MOCKUP]** | Fixed, **no levels or tiers** | Unlocks trade with other players | **[CONFIRMED role/scheme]** |
| `house` | Civic | House | **3 × 3** | 3 tiers, Lv. 1–9 | Population capacity | **[CONFIRMED]** |
| `tavern` | Civic | Tavern | **5 × 5** | Has levels, **unchanged appearance** | Civic vitality/prosperity | **[CONFIRMED]** |
| `hospital` | Civic | Hospital | **6 × 6 [INFERRED FROM MOCKUP]** | 3 tiers, Lv. 1–9 | Medical/civic role; future wound recovery | **[CONFIRMED scheme/no flags]** |
| `academy` | Research | Academy | **10 × 8** | **2 visual tiers**, exact level split **[TBD]** | Technology research | **[CONFIRMED]** |
| `military_camp` | Research | Military Camp | **10 × 8** | **2 visual tiers**, exact level split **[TBD]** | Military research/doctrines | **[CONFIRMED]** |
| `garden` | Decorations | Gardens | Variable **[TBD]** | Variants, levels **[TBD]** | Aesthetic/prosperity | **[CONFIRMED category]** |
| `statue` | Decorations | Statues | Variable **[TBD]** | Variants, levels **[TBD]** | Aesthetic/prosperity | **[CONFIRMED category]** |
| `fountain` | Decorations | Fountains | Variable **[TBD]** | Variants, levels **[TBD]** | Aesthetic/prosperity | **[CONFIRMED category]** |
| `flag_decoration` | Decorations | Flags | Variable **[TBD]** | Variants, levels **[TBD]** | Aesthetic/personalization | **[CONFIRMED category]** |

**Removed from the project roster:** Church, Grand Vault. No separate free-standing corner tower hidden in `wall_segment`; the corner Tower is its own piece. A Gate is a wall replacement rather than an additional freestanding building.

### 7.1 Special appearance rules

- Castle: 10 × 10 at every level; first polished fortress sheet selected as Tier 3, with simpler Tier 1 and Tier 2 stages subsequently created.
- Production: **all four** use the same 6 × 6 grid shape and three distinct styles. The owner finalized the exact progression visuals from selected image references.
- Processing: both use 6 × 6; Tier 1 village-like, Tier 2 better-built, Tier 3 often two-storey/red-tiled with chimneys.
- Military: Barracks and Stables are **10 × 8**, correcting earlier 6 × 6 artwork. Three tiers.
- Engineering: Workshop and Armory **8 × 8**; three tiers.
- Wall/Gate/corner Tower: three **matching** fortification tiers: reinforced wooden construction; plain stone; polished powerful stone. A Gate must stitch into a wall of the same tier.
- Moat: single dark-water appearance with **no tier progression**.
- Watchtower: exceptionally tall on 3 × 3; three architectural tiers.
- Storehouse: 5 × 7 elongated structure; full additional floor at Tier 3.
- Treasury: only two architecture tiers; first is already refined, second grander. Owner did **not** specify exact level thresholds or maximum building level for these two looks.
- Marketplace: levels exist but model appearance is **identical from first placement onwards**; refined open-air gazebo + stalls + paved plaza/greenery.
- Trading Post: no upgrade levels, no progression tiers; fixed polished late-game architecture.
- House: 3 × 3; thatched Tier 1 → wooden roof tiles Tier 2 → another floor and red roof tiles Tier 3. **No flags.**
- Tavern: 5 × 5; a polished fixed Tier-3-like design from the beginning; levels may affect statistics, **never appearance**; **no flags**.
- Hospital: three tiers; **no flags**.
- Academy and Military Camp: **only two appearance tiers**, each on 10 × 8; past generated concept images show inconsistent labels (`1–5 / 6+` versus `1–4 / 5–8`). **Neither is authoritative**. Preserve exact tier boundaries as configurable **[TBD]**.
- Decorations: 3D decorative meshes and small environmental props; their upgrade/variant rules are **[TBD]**.

### 7.2 Tier selection algorithm (ordinary buildings)

For standard nine-level/three-tier buildings:

```text
Require 1 <= buildingLevel <= 9
appearanceTier = floor((buildingLevel - 1) / 3) + 1
Lv. 1,2,3 -> Tier 1
Lv. 4,5,6 -> Tier 2
Lv. 7,8,9 -> Tier 3
```

For two-tier buildings use an explicit data-driven lookup table, **not this formula** until its level breakpoints have been approved. For fixed-appearance buildings use one prefab/model while optionally upgrading statistics. For the Trading Post and Moat, there are no levels.

### 7.3 Universal placement/upgrade invariant

**A building's occupied tile footprint never changes when its appearance tier changes.** Roof overhang, chimneys, flags and upper floors may extend visually into free air, but solid placement/collision footprints are held constant. Upper-storey visuals must not create unexpected ground-level overlap with neighbors. Non-square footprints rotate in 90° increments, swapping width/height when rotated by 90° or 270°.

---

# PART IV — STARTER KINGDOM, GRID GEOMETRY AND TERRITORY

## 8. Starter settlement — [CONFIRMED contents]

**At first spawn** the player owns:

| Item | Starting state |
|---|---|
| Kingdom land | 20 × 20 tile square |
| Castle | One Castle, Lv. 1, 10 × 10 |
| Walls | Lv. 1 wooden, 2 tiles thick, complete boundary |
| Gates | One Lv. 1 gate built into one wall module |
| Corner Towers | Four Lv. 1 wooden towers, 3 × 3, one at each corner |
| House | One Lv. 1 House, 3 × 3 |
| Resource inventory | Stored in the Castle; exact starting quantities **[TBD]** |
| Other buildings | No other prebuilt buildings |
| Outside scenery | Forests, mountains, wheat fields, atmospheric fog |
| Camera | Free in-world camera inside the allowed level area |
| Placement | Grid-snapped, not free placement |

This spec **interprets** the 20 × 20 as inclusive of perimeter defenses; this interpretation was used in the earlier calculations. If the owner wants a *20 × 20 usable interior* instead, all area and placement math must change.

### 8.1 Exact geometric accounting for the 20 × 20 starter

For implementation purposes, the following 2 × 2 modular wall model is a **[PROPOSED]** technical convention that satisfies the confirmed 2-unit wall thickness and 3 × 3 corner Towers.

For a square side `N` (even, `N >= 6`):

```text
Four corner towers:                4 × (3 × 3) = 36 tiles
Straight wall module positions:    4 × ((N - 6) / 2) = 2N - 12
Each wall module footprint:         2 × 2 = 4 tiles
Fortified perimeter occupied area:  36 + 4(2N - 12) = 8N - 12
Interior free of fortifications:    N² - (8N - 12)
```

At **N = 20**:

```text
Total plot:              400 tiles
Wall module positions:    28
Four corner Towers:      36 tiles
Straight wall band:     112 tiles
Perimeter occupancy:    148 tiles  (includes the Gate's replacement slot)
Remaining inside:       252 tiles
Castle:                 100 tiles
Starter House:            9 tiles
Unoccupied after spawn: 143 tiles
```

**Important:** `143 unoccupied tiles` is **area**, not necessarily a single contiguous 143-tile placement zone. A 6 × 6 building needs a contiguous 6 × 6 rectangle (36 tiles), which a badly positioned Castle could block even if free area remains.

### 8.2 Suggested exact starting coordinate layout — [PROPOSED, validated concept]

Coordinate convention for the initial buildable rectangle: integer `(x, y)` with `0 <= x < 20`, `0 <= y < 20`; `(0,0)` is the north-west plot corner. Both endpoints of the following ranges are inclusive.

| Entity / footprint | Initial cells |
|---|---|
| North-west Corner Tower | `x=0..2, y=0..2` |
| North-east Corner Tower | `x=17..19, y=0..2` |
| South-west Corner Tower | `x=0..2, y=17..19` |
| South-east Corner Tower | `x=17..19, y=17..19` |
| North wall | `x=3..16, y=0..1` |
| South wall | `x=3..16, y=18..19` |
| West wall | `x=0..1, y=3..16` |
| East wall | `x=18..19, y=3..16` |
| Gate, south wall | Replaces 2 × 2 module `x=9..10, y=18..19` |
| Castle | `x=2..11, y=3..12` |
| Starter House | `x=3..5, y=14..16` |
| Example Lumberyard slot | `x=12..17, y=3..8` |
| Example Quarry slot | `x=12..17, y=9..14` |

The Lumberyard and Quarry slots are **empty, not starter buildings**. This suggested layout demonstrates that two essential 6 × 6 raw resource producers can physically fit on a 20 × 20 plot, avoiding a progression deadlock before the first expansion. It also leaves a clear south-facing line between the main Gate and the Castle's south side. Check actual entrance orientation and footpaths when visual prefabs are built.

A perfectly centered Castle occupying `x=5..14, y=5..14` would leave narrow strips and may prevent any 6 × 6 producer from fitting. **Do not silently center the Castle** until placement feasibility is tested. All scene objects should be grid-aligned with no hidden ground collision extending beyond footprints.

### 8.3 Startup supply deadlock to avoid

If the player begins with **zero Wood and Stone**, but needs Wood and Stone to build their first Lumberyard and Quarry, the simulation becomes impossible. Resolve by one of these deliberate choices:

- Provide a modest Castle-owned **starter stockpile** sufficient to place at least one Lumberyard, Quarry and introductory expansion **[RECOMMENDED; exact amounts TBD]**; or
- Make the first basic producers free through a one-time tutorial grant.

Whichever mechanism is chosen, avoid unlimited resource generation through demolition/rebuild loops. The player must have a reachable path to every required early resource.

## 9. Kingdom land expansion — [PROPOSED mechanics]

The owner confirmed the **20 × 20 starting plot** but has **not** confirmed the final territory maximum or how quickly land expands. The most recent proposal was **symmetric square expansion by 8 tiles in total side length per purchase** (4 additional tiles on each side), with early expansions available while the Castle is still Level 1.

### 9.1 Proposed expansion formula

```text
Initial side length:          S(0) = 20
Side length after n steps:   S(n) = 20 + 8n
Territory area:               A(n) = (20 + 8n)²
Suggested max side at Castle level C:   Smax(C) = 28 + 8C
Suggested max expansion count at C:     nmax(C) = C + 1
Castle level range:          1..9
```

| Castle Level | Proposed max side | Proposed max tile area | Expansion steps permitted in total |
|---:|---:|---:|---:|
| 1 | 36 × 36 | 1,296 | 2 (`20→28→36`) |
| 2 | 44 × 44 | 1,936 | 3 |
| 3 | 52 × 52 | 2,704 | 4 |
| 4 | 60 × 60 | 3,600 | 5 |
| 5 | 68 × 68 | 4,624 | 6 |
| 6 | 76 × 76 | 5,776 | 7 |
| 7 | 84 × 84 | 7,056 | 8 |
| 8 | 92 × 92 | 8,464 | 9 |
| 9 | 100 × 100 | 10,000 | 10 |

**Not automatic:** An allowed maximum is a *cap*, not a free land grant on every Castle upgrade. Purchasing an expansion is an explicit resource-driven action. Expansion cost, timing, required research and final maximum are all **[TBD]**.

### 9.2 Expansion flow and entity preservation

1. Player enters expansion mode and sees current vs. proposed perimeter, additional land, materials and eligibility.
2. Validation confirms the expanded boundary fits the authored world area and that no required scenery or gameplay structures conflict.
3. On confirmation, the kingdom expands symmetrically into the newly unlocked surrounding tiles.
4. **Existing buildings keep their world coordinates**; do not move the Castle or built structures simply because the territory origin changed.
5. Previous perimeter wall/Gate/corner Tower geometry is regenerated at the new boundary **[PROPOSED]**, preserving their levels and compatible gate positions.
6. A constructed Moat is also regenerated outside the new wall boundary without forcing purchase of every new segment.
7. Camera focus constraints and available placement mask are recalculated.
8. Transaction saves atomically; a failed operation must leave the original boundary and resources untouched.

**Implementation detail:** Keep building world positions stable in a persistent world-grid coordinate system. The allowed plot's bounds expand outward (`minX -= 4, maxX += 4`, similarly for `Y`); do **not** rebase or resnap every existing entity on every expansion. The plotted coordinates in §8.2 are local-to-initial-plot and need an initial world origin transform.

### 9.3 Road/paving treatment — [PROPOSED]

Paths and roads were not part of the named building roster but are important for a believable medieval town. In the first slice, they can be cosmetic, grid-aligned overlays (e.g. 1 × 1 or 1 × 2 path tiles) that do not introduce mandatory logistics/path-network constraints. Road bonuses, roads required for productivity and detailed villager schedules are **[DEFERRED]**.

## 10. Walls, Gates, Corner Towers, Moat and Watchtower

### 10.1 Wall geometry — [CONFIRMED thickness/design; PROPOSED module length]

- Wall segments contain **wall only**, not a pair of integrated crenellated corner towers.
- Walls are **2 grid units thick**, form the straight stretches between Corner Tower pieces and have three matching appearance tiers.
- Use **2 × 2 module length** as a convenient implementation standard **[PROPOSED]**. This enables exact alignment for the proposed even-sided square expansions.
- The wall module's north/south/east/west orientation is computed from its boundary side.
- Tower sockets should join cleanly to the ends of the straight wall runs.
- Adjacent modules should not expose visible cracks, overlapping capitals or missing walkways.

### 10.2 Corner Towers — [CONFIRMED]

- **3 × 3**, each occupies a kingdom corner and joins two perpendicular wall sides.
- Under the initial square perimeter model there are **four**, one per corner.
- Level 1–3: reinforced wooden towers; Level 4–6: undecorated stone; Level 7–9: polished stone, more formidable and decorated.
- Count is tied to the **geometry of the perimeter**, not to the regular one-per-building copy-cap system.

### 10.3 Gates — [CONFIRMED relationship; PROPOSED cap]

- A Gate **replaces** an existing wall segment; it is not placed on top of walls or as a detached structure.
- Gates have no separate normal building-grid footprint; their modular replacement socket is based on the compatible wall system (e.g. 2 × 2 under the proposed layout).
- Starting Gate count is **one**.
- Proposed Gate limits are **Castle Tier 1: 1 Gate; Tier 2: 2 Gates; Tier 3: 3 Gates**. These are **not yet approved**.
- Gate face/orientation must follow wall orientation. On an expanded perimeter preserve logical gate placement (side and fractional side position) where possible.
- Moat crossing automatically creates a bridge/causeway at each Gate **[PROPOSED]**.

### 10.4 Fortification leveling — [PROPOSED]

Rather than asking the player to individually upgrade up to 188 wall modules at a 100 × 100 territory size, use a single **Kingdom Fortification Level** that upgrades the entire connected perimeter (Walls, Corner Towers and Gates) together.

- Initial level = 1.
- Fortification Level from 1 to 9; appearance tiers change at 4 and 7.
- Upgrade action applies atomically to all live perimeter pieces.
- Players may see individual elements selectable for inspection, but their levels remain synchronized.
- Costs should scale sensibly with perimeter length to reflect the larger material investment **[TBD actual formula]**.
- A newly added wall/Gate module takes the current Fortification Level rather than starting at 1.

If the owner later prefers mixed wall levels, revisit the rule; the shared level is not yet confirmed.

### 10.5 Moat — [CONFIRMED]

- One special defensive **kingdom-perimeter feature**, not a manually tiled building.
- **Exactly 3 units wide**, positioned outside the wall and spanning the entire current perimeter.
- Dark deep murky water; visually dangerous and uninviting, with stones, reeds and weathered edges.
- **No building levels or visual progression tiers.**
- The Moat should update with perimeter expansion **[PROPOSED]**.
- It must not consume interior 20 × 20 kingdom building cells if modeled strictly outside the fortifications **[PROPOSED convention; confirm in world sizing]**.
- Bridge alignment is automatic with Gates **[PROPOSED]**.
- Proposed unlock: Castle Lv. 5 **[TBD]**.

### 10.6 Watchtower — [CONFIRMED]

- An independent building, **super-tall**, **3 × 3** ground footprint.
- Exactly **one Watchtower maximum** (owner explicitly named it among unique buildings).
- Three distinct progression tiers, separate from Corner Towers; its primary identity is lookout/surveillance rather than wall-corner defense.
- Proposed unlock at Castle Lv. 3 **[TBD]**.

### 10.7 Perimeter formulas and quick validation

For even square side `N` in the proposed 2 × 2 module scheme:

```text
wallModulePositions(N) = 2(N - 6)
cornerTowerCount(N)    = 4
wall+cornerOccupied(N) = 8N - 12
freeInterior(N)        = N² - (8N - 12)
```

| Side N | Wall module positions (including Gate slots) | Tower count | Fortification tiles | Interior tiles |
|---:|---:|---:|---:|---:|
| 20 | 28 | 4 | 148 | 252 |
| 28 | 44 | 4 | 212 | 572 |
| 36 | 60 | 4 | 276 | 1,020 |
| 52 | 92 | 4 | 404 | 2,300 |
| 100 | 188 | 4 | 788 | 9,212 |

Do not confuse a Gate's replacement module with an **additional** occupied area. All calculations are in logical grid tiles, not polygon counts or rendering triangles.

---

# PART V — BUILDING CAPS, OWNERSHIP AND UNLOCKS

## 11. Different cap rules

The system needs distinct, data-driven cap policies:

1. **Castle-level scaling**: e.g. each Production type grows by `+2` copies per Castle level **[CONFIRMED]**.
2. **Tier-based entitlement**: Storehouses unlock in groups tied to the Castle's current appearance tier **[CONFIRMED]**.
3. **Unique structures**: exactly one in the whole kingdom, regardless of grid expansion **[CONFIRMED for specifically named structures]**.
4. **Geometry-dependent**: perimeter pieces and Moat are generated from the boundary rather than owned as ordinary building copies.
5. **Space/bonus-limited decorations**: number determined by open tiles and any future prosperity rules **[PROPOSED]**.

**Ownership cap is never a placement guarantee:** The allowed copies may exceed currently available free rectangular land. Construction is allowed only when (a) the building is unlocked, (b) the copy limit is not reached, (c) materials are sufficient, (d) the actual footprint fits, and (e) terrain/adjacency requirements pass.

## 12. Production building cap — [CONFIRMED, exact]

For Castle level `C` with `1 <= C <= 9`:

```text
maxCopiesPerProductionType(C) = 3 + 2(C - 1) = 2C + 1
maxAllFourProductionTypes(C) = 4(2C + 1) = 8C + 4
```

This is an **independent cap** for Lumberyard, Quarry, Farm and Mine. Thus Castle Lv. 1 allows at most 3 of each (12 combined), Lv. 2 at most 5 of each, and Lv. 9 at most 19 of each (76 combined).

## 13. Storehouse cap — [CONFIRMED, exact interpretation]

- Resources initially reside in the **Castle**.
- The **first Storehouse unlocks at Castle Lv. 2**; therefore Castle Lv. 1 has **zero placeable Storehouses** despite its Tier 1 allocation being one.
- Castle appearance Tier 1 (Lv. 1–3) allows **one** Storehouse total once unlocked.
- Castle Tier 2 (Lv. 4–6) adds **two**, allowing **three** total.
- Castle Tier 3 (Lv. 7–9) adds **two**, allowing **five** total.

```text
maxStorehouses(C) =
  0  if C == 1
  1  if C == 2 or C == 3
  3  if C in {4, 5, 6}
  5  if C in {7, 8, 9}
```

A Storehouse's **own** level increases its contributed capacity and is distinct from the Castle tier that unlocks copies.

## 14. Unique structures — [CONFIRMED copy limit]

The project owner explicitly designated **one copy** of each of these within a player's kingdom:

`Barracks`, `Armory`, `Workshop`, `Stables`, `Treasury`, `Marketplace`, `Academy`, `Military Camp`, `Hospital`, `Watchtower`.

The Castle is likewise one per kingdom by fundamental game structure. A built unique structure may have many upgrade levels without permitting a second copy.

Tavern and Trading Post were not explicitly named in the unique-building list; **one each is a reasonable proposal, not a confirmed limit**.

## 15. Other count proposals — [PROPOSED, configurable]

### Processing buildings (Foundry and Bakery)

The owner defined their roles and footprints, **not copy-limit growth**. A prior proposal was to add one additional of each processing building every two Castle levels:

```text
maxBakeries(C) = ceil(C / 2)
maxFoundries(C) = ceil(C / 2)
```

- Lv. 1–2: up to 1 of each.
- Lv. 3–4: up to 2 of each.
- Lv. 5–6: up to 3 of each.
- Lv. 7–8: up to 4 of each.
- Lv. 9: up to 5 of each.

Earlier design reasoning assumed one equivalently upgraded processor could process the output of roughly four equivalently upgraded raw producers; **this is an initial tuning target, not a measured/economy-approved production rate**.

### Houses

Proposal: `maxHouses(C) = 2C + 1`, mirroring each Production type; starts with one existing House, cap three at Castle Lv. 1. This is not an owner-confirmed number. House upgrades can increase population capacity without requiring an excessive number of new houses.

### Gates

Proposal: max Gates by **Castle tier** = 1 / 2 / 3, respectively. Confirm later. Towers at corners are dictated by the perimeter, and the Moat is one region-wide feature.

### Decorations

No confirmed per-type count. Proposal: permit many placeable copies subject to fit and a diminishing statistical prosperity bonus (no arbitrary cosmetic placement ceiling unless performance demands one).

## 16. Complete cap table by Castle level

In this table, **Production** and **Storehouses** are owner-approved. **Processors** and **Houses** are proposed defaults. All values are *maximum permitted owned copies*, not mandatory construction amounts.

| Castle Lv. | Each Production type **[CONFIRMED]** | All four Production | Each processor **[PROPOSED]** | Houses **[PROPOSED]** | Storehouses **[CONFIRMED]** |
|---:|---:|---:|---:|---:|---:|
| 1 | 3 | 12 | 1 | 3 | 0 |
| 2 | 5 | 20 | 1 | 5 | 1 |
| 3 | 7 | 28 | 2 | 7 | 1 |
| 4 | 9 | 36 | 2 | 9 | 3 |
| 5 | 11 | 44 | 3 | 11 | 3 |
| 6 | 13 | 52 | 3 | 13 | 3 |
| 7 | 15 | 60 | 4 | 15 | 5 |
| 8 | 17 | 68 | 4 | 17 | 5 |
| 9 | 19 | 76 | 5 | 19 | 5 |

### 16.1 High-level space sanity check at Castle 9 — [PROPOSED full-cap scenario]

Assuming all proposed caps plus one of each usual unique structure, the following ground area is a useful validation target:

```text
76 raw Production buildings × 36 tiles          = 2,736
10 processors × 36 tiles                         =   360
19 Houses × 9 tiles                              =   171
5 Storehouses × 35 tiles                         =   175
1 Castle × 100 tiles                             =   100
12 other unique non-Castle structures*           =   695
--------------------------------------------------------
Approximate required building footprints          = 4,237 tiles
100×100 proposed territory interior (no walls)    = 9,212 tiles
```

`*` This count includes Barracks, Stables, Workshop, Armory, Watchtower, Marketplace, Treasury, Trading Post, Tavern, Hospital, Academy, Military Camp. It excludes decorations and paved roads. Trading Post and Hospital footprint assumptions are provisional; not every unique building's unlock is confirmed. This is **not** a requirement to force players to build every permitted structure. It demonstrates that a 100 × 100 proposed final plot leaves considerable room for creativity and roads.

## 17. Proposed building unlock roadmap — [PROPOSED unless indicated]

| Castle level | Recommended new access / event |
|---|---|
| 1 | Starter Castle/House/fortifications **[CONFIRMED]**; basic raw producers/processing and small decorations **[PROPOSED timing]** |
| 2 | First Storehouse **[CONFIRMED]**; Barracks, Tavern **[PROPOSED]** |
| 3 | Marketplace, Stables, Workshop, Academy, Watchtower **[PROPOSED]** |
| 4 | Armory, Hospital, Military Camp **[PROPOSED]**; Storehouse cap increases to 3 **[CONFIRMED]** |
| 5 | Moat and Trading Post **[PROPOSED]**; Treasury by Player Level milestone **[CONFIRMED gate type, threshold TBD]** |
| 6 | Advanced resource processing, building efficiency, research **[PROPOSED]** |
| 7 | Final appearance tier and Storehouse cap increases to 5 **[CONFIRMED]** |
| 8 | Higher building/production efficiencies and more land **[PROPOSED]** |
| 9 | Maximum Castle building copy caps; final architectural growth **[CONFIRMED 9 Castle levels]** |

**Do not conflate:** Castle-level **unlock conditions** versus player-level **unlock conditions**. The Treasury specifically becomes available at a player-level milestone, not automatically because the player acquired a given Castle level. The original assistant suggestion was Player Lv. 25, but this number remains **[TBD]**.

---

# PART VI — PLAYER XP, CASTLE LEVELS AND OVERALL PROGRESSION

## 18. Mutual progression dependency — [CONFIRMED goal]

The owner described two linked rules:

1. Players must upgrade the **Castle** to meaningfully advance their player level/progression.
2. The **player's own level** reciprocally unlocks the **next Castle level**.
3. There is no established final maximum player level; the required level for successive Castle upgrades should climb progressively rather than following a flat interval.

The specific deadlock-safe implementation below was previously **proposed**, not yet approved.

## 19. Proposed solution: Castle-gated player level ceilings

- Player gains XP from **meaningful kingdom development**.
- Current Castle level sets the highest **spendable/unlockable Player Level** until the next Castle upgrade.
- At the current level ceiling, the player becomes eligible for the next Castle upgrade (subject to resource costs).
- Completing the Castle upgrade raises the ceiling and allows further player levels.
- XP earned while capped is **banked**, not destroyed; no player is punished for continuing to play while preparing for a Castle upgrade.
- XP thresholds/level gain should be separate from resources; merely having XP does not pay Castle upgrade materials.

### 19.1 Proposed player-level milestone table

| Castle Level | Player Levels accessible at this Castle | Player Level required to build next Castle |
|---:|---|---:|
| 1 | 1–4 | 4 (unlock Castle 2) |
| 2 | 5–9 | 9 (unlock Castle 3) |
| 3 | 10–15 | 15 (unlock Castle 4) |
| 4 | 16–22 | 22 (unlock Castle 5) |
| 5 | 23–30 | 30 (unlock Castle 6) |
| 6 | 31–39 | 39 (unlock Castle 7) |
| 7 | 40–49 | 49 (unlock Castle 8) |
| 8 | 50–60 | 60 (unlock Castle 9) |
| 9 | 61+ | No further Castle upgrade currently defined |

**Interpretation detail:** When the Castle advances, player levels are no longer blocked at the previous ceiling. The UI can use either an immediate unlock of levels already supported by banked XP or a staged claim/progression animation; the effective XP must be retained. Do not automatically treat every Castle upgrade as granting a fixed number of levels without XP, unless the owner chooses that alternative.

### 19.2 Proposed sources of XP

- Building a new kind of structure (one-time discovery bonus).
- Constructing a building and meaningfully upgrading it.
- Unlocking or completing a production chain.
- Reaching resource, housing and settlement milestones.
- Expanding territory.
- Completing introductory/persistent objectives.
- Research projects once the research system is functional.

**Exploit prevention:** No repeatable XP from demolishing/rebuilding the same building at a profit or infinitely placing/removing free tiles. Prefer progress-based milestones, first-time achievements and clearly bounded repeat XP.

**[TBD]**: exact XP curve, per-action rewards, catch-up behavior if upgrades unlock multiple levels, whether player levels may extend indefinitely after Castle 9, and whether there is an endgame prestige track.

---

# PART VII — SIX-RESOURCE ECONOMY AND STORAGE

## 20. Canonical resource definitions — [CONFIRMED]

The Phase 1 economy has **exactly six named core material resources**:

| Resource ID | Display name | Origin | Main downstream use |
|---|---|---|---|
| `wood` | Wood | Lumberyard | Construction, building upgrades, wooden equipment |
| `wheat` | Wheat | Farm | Input to Bakery |
| `stone` | Stone | Quarry | Construction, walls/stone buildings, upgrades |
| `iron_ore` | Iron Ore | Mine | Input to Foundry |
| `food` | Food | Bakery processes Wheat | Planned consumption, future army expeditions |
| `iron` | Iron | Foundry processes Iron Ore | Equipment, metalworks, advanced buildings |

**No seventh currency is approved.** Earlier brainstorming mentions gold, coins, prestige and trade value in broader Goodgame Empire comparisons, but do **not** silently add Gold to the Phase 1 core material economy. The Treasury's detailed functionality is therefore **[TBD]** until a separate monetary/wealth system is explicitly designed.

### 20.1 Resource flow — [CONFIRMED]

```text
LUMBERYARD ───────────────────────────────> WOOD ──> CONSTRUCTION
QUARRY ──────────────────────────────────> STONE ─> CONSTRUCTION
FARM ───────────> WHEAT ───> BAKERY ─────> FOOD ──> DELIBERATE CONSUMPTION
MINE ───────────> IRON ORE -> FOUNDRY ───> IRON ──> EQUIPMENT / ADVANCED BUILDINGS
```

Wood and Stone are used directly as obtained. **Wheat must be turned into Food** for food consumption, and **Iron Ore must be refined into Iron** before use as the refined metal. No constant soldier-starvation loop may be introduced.

## 21. Production simulation — [PROPOSED rules / formulas]

Every raw producer has a base production rate and a current building level. An extensible formula is:

```text
rawProductionPerHour = baseRatePerHour
                     × levelMultiplier[buildingLevel]
                     × researchMultiplier
                     × optionalAllowedModifiers
```

For Phase 1, prefer a simple deterministic calculation and store actual `ratePerSecond` internally. Exact base rates and multipliers are **[TBD]**, and the system should handle fractional accumulation without systematic rounding losses.

Sample upgrade behavior **[PROPOSED]**:

- Higher level improves production throughput.
- Visual prefab changes only at the specified appearance tier threshold.
- Two buildings of the same type can coexist at different levels and rates.
- Paused buildings produce nothing; resuming continues from their preserved state.
- A full inventory halts relevant production gracefully.

Keep economy simulation in services/data, not MonoBehaviour `Update()` per building. Recompute active rates when levels, counts, research, or other modifiers change.

## 22. Processing — [CONFIRMED conversion paths; PROPOSED operation]

Two recipes must be supported:

```text
Bakery:  Wheat (quantity TBD) -> Food (quantity TBD)
Foundry: Iron Ore (quantity TBD) -> Iron (quantity TBD)
```

Each recipe requires:

- Input resource ID(s), input quantity.
- Output resource ID(s), output quantity.
- Crafting duration / throughput, modified by processor level.
- Input availability check; enough free space for output.
- User-controlled enabled/paused state.
- Optional minimum reserve threshold for raw materials **[PROPOSED]**.

**Important transaction rule:** Do not consume the input unless the complete processing operation can produce or reserve room for the result. Interrupted conversion must save its current progress or roll back consistently, never duplicate or destroy materials arbitrarily.

Processor capacity proposal: **roughly one Bakery per four Farms** and one Foundry per four Mines of comparable level. This is a balancing hypothesis; actual output ratios, recipes and durations require iteration.

## 23. Storage architecture — [CONFIRMED role; PROPOSED detailed model]

- At the start, all resources are **stored in the Castle**.
- Storehouses begin unlocking at **Castle Lv. 2**, following the exact 0/1/3/5 copy caps.
- Proposed: treat the Castle and all Storehouses as contributing to a **single shared kingdom inventory**, avoiding needless manual hauling between individual bins during Phase 1.
- Each resource has a separate tracked current quantity and effective maximum capacity **[PROPOSED]**.
- Castle base capacity can improve with Castle levels; Storehouse capacity improves with Storehouse levels **[PROPOSED]**.

Example capacity formula (NO numeric values finalized):

```text
maxCapacity(resource) = castleBaseCapacity(resource, castleLevel)
                      + sum(each built storehouse capacityContribution(resource, storehouseLevel))
                      + optionalResearchCapacityBonus(resource)
```

**[TBD]**: Per-resource vs common bulk capacity; exact base capacities and Storehouse contribution curves; level cost; whether Warehouse capacities should apply uniformly or specialize by resource.

Storage-full behavior: output production pauses once it cannot fit; no overflow items are silently destroyed, no decay occurs, and no special offline punishment is imposed.

## 24. Offline progression and time fairness — [CONFIRMED principles]

**Absolutely no player-inactivity punishment** in the production/construction system:

- Buildings never degrade just because the player is away.
- Troops do not continuously starve/desert offline; military supplies are later consumed **on deliberate deployment/campaign actions**, not as a destructive daily upkeep timer.
- No random NPC plundering or forced multiplayer invasions of inactive home kingdoms.
- Resource production may continue while offline **until storage fills**; then it pauses harmlessly.
- Construction or queued upgrades may complete without login pressure **[PROPOSED operational policy]**.
- Paused factories or factories lacking input remain paused safely.
- Player returns to owned buildings/armies and accumulated progress intact.

**Implementation suggestion:** Use an elapsed-time/production-interval simulation on load (and at suitable checkpoints) rather than literally running the whole Unity scene when offline. Preserve fixed-point/fractional remainders. Bound computational work by production events or closed-form integration. A very long absence must not cause millions of loops or excessive memory use.

For local saves, store UTC timestamps and authoritative saved quantities. Handle system clock rewinds safely (negative elapsed time becomes zero or is otherwise rejected). Server-authoritative time and anti-cheat are a future multiplayer concern. Do **not** introduce a short offline accumulation cap that punishes players for being away; storage limits already bound output.

## 25. Non-resource building gameplay roles

| Building | Phase 1 role / implementation boundary |
|---|---|
| Castle | Core progression, building unlocks, Castle-owned storage |
| Barracks | Infantry production/recruitment UI and future system hook; full warfare **[DEFERRED]** |
| Stables | Horse/cavalry unlock/recruitment hook; cavalry combat **[DEFERRED]** |
| Workshop | Defense tool catalog/production hook; deployment in siege **[DEFERRED]** |
| Armory | Siege tools and equipment production/catalog hook; warfare usage **[DEFERRED]** |
| Academy | Research access/building-level system; actual research tree **[TBD initial subset]** |
| Military Camp | Military doctrine/research access; field tactics **[DEFERRED]** |
| Marketplace | Internal commerce; initial exchange mechanics **[TBD]**; visual remains fixed |
| Trading Post | Unlock cross-player trading when multiplayer launches; can be a visibly locked future-feature structure in Phase 1 |
| Treasury | Wealth protection/financial function **[TBD]**, as Gold is not part of the confirmed six-resource core |
| House | Population capacity/kingdom prosperity **[PROPOSED math]** |
| Tavern | Civic prosperity/vitality **[PROPOSED math]**; appearance fixed |
| Hospital | Healing/civic service; military injury system future; upgrades and visual tiers can exist in Phase 1 |
| Watchtower | Surveillance/lookout; visible alert/exploration feature **[TBD]** |
| Moat/Walls/Gates/Towers | Fortification visibility and upgrades, future siege defense stats |
| Decorations | Aesthetic improvements; bounded prosperity bonuses **[PROPOSED]** |

A building should not claim to perform unavailable mechanics. Label future functions as preview/locked in UI if the building is constructible before the relevant subsystem ships.

## 26. Construction and upgrade economics — [TBD numeric balance]

Earlier preferred direction: short, predictable builds rather than hours/days of grinding; no paid speed-ups.

| Category | Illustrative duration target **[PROPOSED]** |
|---|---|
| Basic structure | Instant–10 seconds |
| Standard upgrade | 10–45 seconds |
| Large military structure | 30–90 seconds |
| Major landmark | 1–3 minutes |
| Regional wonder (future) | Meaningful milestone, not forced idle hours |

Design upgrades as **configuration rows per building per level**:

```text
UpgradeDefinition {
  fromLevel, toLevel,
  resourceCosts: { wood, stone, wheat, ironOre, food, iron },
  durationSeconds,
  playerLevelRequirement?, castleLevelRequirement?,
  unlockedFeatures[],
  productionMultiplier?, storageCapacityDelta?, populationCapacityDelta?
}
```

Only relevant costs are nonzero. No final cost numbers, exchange rates, build times, repair costs or rewards are approved. Keep every tunable value in a table/asset; do not hardcode scattered balance constants into UI or prefabs.

### 26.1 Moving, selling and upgrading — [PROPOSED]

- Players may reposition their owned buildings on valid grids without losing all progression.
- Move operation checks rotation and footprint before changing world state; cancel restores original position.
- Demolish/sell offers at most a reasonable **non-exploitable** partial refund; exact percentage **[TBD]**.
- Building upgrade changes simulation level and appearance (only at tier boundaries), but not footprint.
- At max level an upgrade button becomes disabled with a readable reason.
- Construction costs deducted **once** on successful transaction, never on ghost preview or failed placement.
- Resource shortages should prevent an action, not trigger destructive penalties.

---
---

# PART VIII — CONSTRUCTION INTERACTION AND UI FLOWS

## 27. Player interaction model

### 27.1 Build menu and placement

Proposed flow:

1. Open **Build** menu and choose a category (Government, Production, Processing, Military, Engineering, Defense, Economy, Civic, Research, Decorations).
2. Each tile shows the building's name/thumbnail, footprint, current built count / permitted count, cost, level/unlock requirements and availability state.
3. Click an unlocked, affordable entry to enter placement mode.
4. Show a 3D semi-transparent ghost at the hovered snapped grid position with an optional footprint overlay.
5. Ghost is green if valid, red if invalid; show the specific reason (`Outside territory`, `Occupied tiles`, `Max copies reached`, `Insufficient Wood`, `Requires Castle 3`, etc.).
6. Use `Q/E` or another remappable action to rotate by 90° **[PROPOSED binding]**.
7. Confirm to atomically deduct materials and place/queue the structure; cancel without changes.
8. After confirmation, select the new structure and display its status and future upgrade affordance.

All placement calculations should work in the logical grid, not by fuzzy mesh bounds. Decorative overhangs should not invalidate an otherwise legal adjacent placement unless an intentional explicit clearance rule exists.

### 27.2 Select/inspect/upgrade

- Click structure to show its category-specific information panel.
- Upgrade action previews stats and any tier-appearance change.
- Verify exact current level and resources **at the moment of confirmation**.
- If successful, deduct materials and start a short timer or instant transition as defined by configuration.
- On completion, update simulation stats and replace/apply the appropriate visual tier; preserve instance ID, position and rotation.
- At Level 9, show `Max Level`; for fixed-appearance buildings, change statistics but **not** the mesh.
- For Trading Post and Moat, **do not show a generic Upgrade action**.

### 27.3 Move a building

- Enter Move mode from selection.
- Original building's occupancy is provisionally released for validation, while original state remains available for rollback.
- User previews a new location/rotation; ghost remains invalid if it collides with other entities.
- Confirm changes transform+occupied cells in one transaction; cancel restores original without cost or loss.
- Unique building identity, level, timers, and inventory references must survive a move.
- The Castle's movability has **not** been confirmed; default to **not movable** until decided. Perimeter pieces use an expansion/perimeter editor, not generic moving.

### 27.4 Roads and environmental decoration

If roads/path paving ship in Phase 1, treat them as lightweight grid-aligned surface decals/tiles, not independent economic buildings. Keep collision and building-placement layering explicit. Decorative Gardens/Flags may have their own clear per-instance footprint; exact sizes remain **[TBD]**.

## 28. UX feedback rules

- Show currency/material shortages as amounts, not merely a red button.
- Confirm *why* the structure cannot be placed or upgraded.
- Distinguish **locked**, **unaffordable**, **no space**, **count limit reached**, **already constructed unique** and **queued**.
- Use quick tooltips for upgrade thresholds and performance gains.
- Show a visual effect at exactly Level 4 and Level 7 for normal 3-tier buildings, not a misleading model change every level.
- Keep the camera usable while inspecting or previewing buildings.
- Provide a sensible default camera focus after loading and after expansion.
- Permit key remapping and adjustable mouse camera speed **[PROPOSED]**.
- Show first-time tutorials in brief, dismissible steps; no countdown punishments.

## 29. Early tutorial loop — [PROPOSED]

First playable target:

1. Spawn on the 20 × 20 plot with one Lv. 1 Castle, its Lv. 1 fortifications and one Lv. 1 House; show all six resource counters.
2. Learn pan/zoom/rotate, select Castle and read the current Player Level / Castle Level requirement.
3. Place one **Lumberyard** in a valid 6 × 6 area; observe Wood accumulation.
4. Place one **Quarry** in another 6 × 6 area; observe Stone accumulation.
5. Upgrade one producer; explain that appearance changes at its first tier threshold, not necessarily on that first upgrade.
6. Purchase first expansion, 20 × 20 → 28 × 28; the wall perimeter visibly relocates outward without destroying structures.
7. Place Farm and Mine, then Bakery and Foundry as build space, materials and proposed unlocks permit.
8. Observe Wheat → Food and Iron Ore → Iron conversion; pause/resume a processor.
9. Gain development XP to reach the first Castle requirement and perform the Castle Lv. 1 → 2 upgrade.
10. Unlock and place the first Storehouse; demonstrate shared storage and larger capacity.
11. Save, close, re-open, and show that all levels, resources, elapsed-time progress and positions persisted.

**Reachability tests are mandatory:** The starter stockpile and first expansion costs must allow this sequence without cheats, resource soft locks or needing offline waiting. Early-game time-to-first-producer and time-to-first-expansion are **[TBD]** tuning metrics; keep them short.

---

# PART IX — UNITY PROJECT AND SOFTWARE ARCHITECTURE

## 30. Engine and toolchain direction

- **Engine:** Unity 6 LTS with **URP** was the earlier suggested baseline **[PROPOSED]**; confirm exact installed Unity version/package compatibility before generating project commands.
- **Primary authoring:** Unity editor and command-line/batch interfaces available in the installed version.
- **Coding assistant:** Codex to implement discrete work packages, run tests and inspect logs.
- **Language:** C#.
- **Presentation:** 3D stylized art with Grid/GridLayout or custom deterministic grid service.
- **Camera:** Cinemachine where appropriate **[PROPOSED]**; can also use a clear custom orbit/pan controller.
- **Configuration:** ScriptableObjects for asset declarations and tunables, optionally export/import JSON for balancing.
- **Data persistence:** Versioned local JSON or binary save **[PROPOSED: JSON first]**.
- **Navigation:** Unity NavMesh or another suitable navigation system for eventual villagers **[DEFERRED]**; production simulation needs no moving agents.
- **Multiplayer:** Not necessary for the first working economy/kingdom loop; design stable simulation interfaces that can later move to a server.

**Do not invent Unity CLI syntax.** Codex should first inspect the actual Unity installation, platform, project version and available command-line or editor automation hooks, then use valid headless build/test invocations for that environment. The project needs both editor play mode and repeatable command-line tests.

## 31. Architectural principle: authoritative model, replaceable view

The Unity scene, animations and particle systems are **views of saved simulation state**, not the sole source of truth. Each rule can be tested without a camera, terrain mesh or rendered prefab.

```text
                       PRESENTATION / INPUT
       HUD, UI Panels, Camera, Grid Ghost, 3D Building Prefabs
                                |
                           Game Commands
                                v
                       APPLICATION SERVICES
       BuildService | UpgradeService | MoveService | ExpandService
       UnlockService | InventoryService | ProgressionService
                                |
                                v
                        DOMAIN / SIMULATION
   WorldGrid | BuildingInstances | ResourceLedger | ProductionSystems
   RecipeProcessor | PlayerXP | CastleLevels | PerimeterGeometry
                                |
                           Save/Load API
                                v
                       PERSISTENCE AND CONTENT
       Versioned Saves | ScriptableObject Definitions | Config Tables
```

Optional events (`BuildingPlaced`, `BuildingUpgraded`, `ResourceChanged`, `TerritoryExpanded`, `CastleLeveled`) can notify UI and visuals. Do not make gameplay correctness depend on observer order or a Unity object existing in the scene.

## 32. Suggested Unity project folders — [PROPOSED]

```text
Assets/
  _Game/
    Scenes/
      Bootstrap.unity
      KingdomGameplay.unity
    Art/
      References/              # imported concept sheets; not game geometry
      Models/
      Materials/
      Textures/
      VFX/
      Prefabs/
        Buildings/
        Defenses/
        Decoration/
        UI/
    Audio/
    Data/
      Buildings/
      Levels/
      Economy/
      Unlocks/
      Research/
      VisualTheme/
    Scripts/
      Core/
        IDs/
        Math/
        Events/
        Time/
      Domain/
        Buildings/
        Economy/
        Progression/
        Territory/
        Fortifications/
      Application/
        Commands/
        Services/
      Presentation/
        Camera/
        Placement/
        Buildings/
        UI/
        VFX/
      Persistence/
      Editor/
    Tests/
      EditMode/
      PlayMode/
Docs/
  PHASE 1 DESIGN.md
```

This is a maintainability suggestion, not a strict dependency. If Codex is working in an existing Unity repository, **adapt to its folder structure and assembly definitions** instead of destructively restructuring everything.

## 33. Domain entities and suggested data contracts

### 33.1 Building definition (asset/config, not a placed instance)

Recommended fields:

```yaml
BuildingDefinition:
  id: 'lumberyard'                    # stable string or GUID, never localized
  displayName: 'Lumberyard'
  category: 'Production'
  footprint: { width: 6, height: 6 }
  maxUpgradeLevel: 9
  appearanceScheme: 'THREE_TIER'
  tierRanges: [[1,3],[4,6],[7,9]]
  copiesCapRule: 'PRODUCTION_CASTLE_SCALING'
  unlockRule: 'CONFIGURABLE'
  upgradeTableId: 'lumberyard_upgrade_costs'
  productionDefinitionId: 'wood_production'
  visualPrefabs: ['tier1', 'tier2', 'tier3']
```

For unique buildings use `copiesCapRule: UNIQUE_ONE`. For Storehouses use `STOREHOUSE_BY_CASTLE_TIER`. For walls use `PERIMETER_GENERATED`, not regular placement. For Marketplace/Tavern use `FIXED_APPEARANCE_WITH_LEVELS`; for Trading Post/Moat use `NO_LEVELS`.

**Recommended concept:** `AppearanceScheme` should be separate from `maxUpgradeLevel`. A two-tier Treasury may have a configurable upgrade-level count, and a Marketplace can have nine gameplay levels but exactly one model.

### 33.2 Building instance (save state)

```yaml
BuildingInstance:
  instanceId: 'stable-unique-id'
  definitionId: 'lumberyard'
  gridAnchor: { x: 12, y: 3 }
  rotationQuarterTurns: 0             # 0,1,2,3
  level: 1
  active: true
  constructionOrUpgrade:
    state: 'IDLE'                      # IDLE, BUILDING, UPGRADING, etc.
    targetLevel: null
    finishesAtUtc: null
  processStateId: 'optional-processor-state'
```

Store world-grid coordinates independently of world terrain transforms. Do **not** serialize a Unity `GameObject` or prefab as the sole save representation. Resolve visuals from `definitionId + calculatedAppearanceTier` on load.

### 33.3 Territory and defense state

```yaml
TerritoryState:
  sideLength: 20
  worldGridMin: { x: 0, y: 0 }
  castleLevel: 1
  fortificationLevel: 1          # only if shared-level proposal approved
  gates:
    - { side: 'SOUTH', moduleIndex: 3 } # proposed starting slot: x=9..10
  moatBuilt: false
  expansionStep: 0
```

**Note:** Under the exact starter coordinates in §8.2, the south Gate at x=9..10 is the **fourth** 2 × 2 module east of `x=3..4` (zero-based `moduleIndex=3`). The example is consistent with that coordinate plan. Use world positions or relative side positions as needed when expanding.

### 33.4 Resource ledger

```yaml
ResourceInventory:
  amounts:
    wood: 0
    wheat: 0
    stone: 0
    iron_ore: 0
    food: 0
    iron: 0
  fractionalRemainders: {}        # if working in fixed-point/fractions
```

Keep capacities computed from building instances/config rather than duplicating capacity numbers in unrelated UI state, unless cached with clearly defined invalidation.

## 34. Key services and responsibilities

| Service | Core responsibility |
|---|---|
| `WorldGridService` | Coordinate/world transforms, occupied cells, rotation and valid rectangles |
| `BuildingCatalog` | Definition lookup, stats, appearance tier and footprint metadata |
| `PlacementService` | Query ghost validity and apply atomic placement |
| `BuildingUpgradeService` | Level eligibility, costs, timing, prefab tier transitions |
| `BuildingMoveService` | Ghost move validation and safe commit/rollback |
| `OwnershipCapService` | Production scaling, Storehouse groups, unique ownership, special rules |
| `UnlockService` | Castle gates, player-level gates, research prerequisites and unavailable reasons |
| `InventoryService` | Six-resource ledger, deductions, capacity and atomic transfers |
| `ProductionService` | Effective output rate, storage saturation, pause/resume |
| `ProcessingService` | Recipe input/output, throughput, queue/progress, reserve levels |
| `ProgressionService` | XP, player-level ceiling/overflow, Castle upgrade eligibility |
| `TerritoryExpansionService` | Eligibility, bounds change, land costs, perimeter rebuild |
| `PerimeterGenerator` | Wall/Gate/Tower module placement and correct joins |
| `MoatGenerator` | Outer 3-wide ring, terrain transition, Gate bridge gaps |
| `CameraBoundsService` | Dynamic clamp based on territory/world fog boundary and camera frustum |
| `SaveGameService` | Serialize/load migrations, timestamps and atomic writes |
| `VisualBuildingPresenter` | Spawn correct tier meshes from model state, update animations/VFX |
| `UIController` | Resource HUD, build catalog, selection panel, prompts/notifications |

Keep the system adaptable if names/technologies change; these are responsibilities, not necessarily one MonoBehaviour per row.

## 35. Placement algorithm and invariants

### 35.1 Logical grid

- A buildable tile is `(x,y)` in a shared integer world grid.
- Every ordinary building has a positive integer width and height from its definition.
- Base orientation (0°/180°) uses `(width,height)`; 90°/270° swaps them.
- Each occupied footprint is an axis-aligned integer rectangle of grid cells.
- A placement is valid only when **every** cell is inside the currently unlocked buildable region and not occupied by an incompatible blocker.
- Hard perimeter pieces, special moat terrain, protected scenic objects, reserved tutorials/entry corridors and Castle entry clearance must be respected through explicitly defined tile layers.
- One logical entity owns its occupancy cells; visuals can extend above or beyond the tile footprint only as safely specified.

### 35.2 Pseudocode

```text
CanPlace(definition, anchor, rotation, ignoreInstanceId = null):
    if not IsUnlocked(definition): return Locked
    if OwnedCount(definition.id) >= MaxCopies(definition): return CopyLimit
    cells = RotatedFootprintCells(definition, anchor, rotation)
    if any cell outside current allowed build mask: return OutsideTerritory
    if any cell blocked by another entity except ignoreInstanceId: return Overlap
    if terrain/clearance condition fails: return TerrainOrAccess
    if resource balance insufficient: return InsufficientResources
    return Valid

PlaceBuilding(command):
    revalidate all preconditions against current model state
    start an atomic state transition
    reserve/deduct construction resources exactly once
    create instanceId and occupancy record
    persist state and raise model event
    trigger visual spawn/animation
    commit transaction
```

Do not rely solely on `Physics.OverlapBox` because roofs, fences and concept-asset mesh bounds may be inconsistent with the explicit grid footprint.

## 36. Time model and deterministic resource simulation

For Phase 1, simulate at a reliable interval or via elapsed-time integration:

- Base rate derives from data; building count and modifiers are applied deterministically.
- Avoid per-frame writes of save data or resource quantities.
- Track fractional production so tiny rates are not rounded to zero.
- Process recipe conversions in coherent, atomic production steps.
- Handle input shortages, storage limits and process pauses in a deterministic order.
- Offline catch-up uses the same resource constraints and processing logic as normal time, not a more generous or more punitive parallel calculation.
- Long elapsed intervals require efficient batching/event boundaries rather than unbounded second-by-second iteration.

**[TBD]**: fixed-point unit scale, production tick size, whether output storage is reserved at conversion start or only committed at completion, and simultaneous processor contention rules. Tests must assert mass balance and no inventory duplication.

## 37. Save/load design

Prefer one complete logical snapshot with version number, checksum/backup or atomic temp-file rename **[PROPOSED]**. Suggested schema:

```json
{
  "saveVersion": 1,
  "saveId": "example-unique-id",
  "savedAtUtc": "2026-11-15T12:00:00Z",
  "player": {
    "level": 1,
    "xp": 0,
    "bankedXp": 0
  },
  "kingdom": {
    "castleLevel": 1,
    "sideLength": 20,
    "expansionStep": 0,
    "worldGridMin": { "x": 0, "y": 0 },
    "fortificationLevel": 1,
    "moatBuilt": false,
    "gates": [ { "side": "SOUTH", "moduleIndex": 3 } ]
  },
  "inventory": {
    "wood": 0,
    "wheat": 0,
    "stone": 0,
    "iron_ore": 0,
    "food": 0,
    "iron": 0
  },
  "buildingInstances": [],
  "processingStates": [],
  "completionMilestones": [],
  "researchState": {}
}
```

**Illustrative schema, not a ready starter save**: a real fresh save must also contain the initial Castle and House instances, consistent perimeter state and nonzero tutorial materials if that method is approved. Construction/upgrade timers and fractional production must be persisted. Type-specific default values must be reconstructed by validated migrations, not guessed arbitrarily.

Save **atomically** after important commands and at controlled intervals. Recover a backup after file corruption; support version migrations before shipping new builds. On load, validate no overlapping footprints, invalid resource counts, impossible levels, missing definitions, or camera/territory extents outside the world.

## 38. Art implementation and prefab strategy

**The generated images are reference sheets, not 3D assets.** Each will need original game-ready meshes/prefabs, materials, lightmap policy and optional animations.

- One `BuildingDefinition` can reference up to three tier prefabs or an assembly of upgradeable modular parts.
- The same `BuildingInstance` remains alive when the view changes tier; only its visual representation is replaced/updated.
- Share components: wood beams, modular stone wall blocks, doors, arches, roof tiles, chimneys, barrels, pallets, lanterns, fences, flowerbeds, signs and red pennants.
- Separate **logical footprint (grid)** from the renderer's floor decal/landscaping.
- For performance use mesh instancing/LOD where useful; avoid excessive unique materials.
- Different houses may share a compact mesh kit but keep the 3 × 3 footprint across levels.
- Border meshes must join seamlessly at all Wall/Gate/Tower combinations and tier transitions.
- Environment scenery (far trees, wheat fields, mountains) can use simpler LOD/impostors.
- No visible workers, citizens or soldiers are required for resource production to function; add ambient actors/animations later without affecting simulation outcomes.

---
---

# PART X — ASSET REFERENCE INDEX

## 39. Existing concept imagery and source-of-truth policy

The concept-art conversations generated reference sheets for all asset categories. The filenames below refer to **existing concept files from the working conversation environment**, not automatically imported Unity textures or meshes. When moving this spec into a local repo, manually copy/download the desired reference images into a dedicated art-reference directory and relink them as needed. A standalone Markdown file will not automatically bundle image bytes.

**Authoritative art references follow the owner's most recent explicit selection or revision.** Earlier generated concepts are exploratory and may display old footprints, labels or unwanted structures.

### 39.1 Primary approved direction and consolidated category sheets

| Area | Main reference filename | Notes |
|---|---|---|
| **UI style / Castle progression** | `castle_government_building_progression.png` | Important final Castle progression sheet, dark gold-trimmed UI reference |
| **Production final 4-building comparison** | `production_buildings_concept_sheet.png` | Final four Production progression concepts assembled from chosen visuals |
| **User-selected original UI direction** | `Medieval Kingdom Building Progression Infographic-3.png` | User explicitly selected the **Castle progression and UI/labels only** from this collage; **do not reuse its Production imagery as final** |
| **Owner-selected individual Production visuals** | `Isometric Castle and Production Progression Sheet-2.jpg` | Reference image containing the 3-stage Lumberyard, Quarry, Wheat Farm, Iron Mine progression assembly |
| Original broad asset exploration | `government_castle_concept_sheet.png`, `civic_fantasy_building_asset_sheet.png`, `isometric_defense_buildings_concept_sheet.png` | Early reference sheets; not authoritative over later corrections |

### 39.2 Individual or revised building sheets

| Asset | Reference filename | Important validation |
|---|---|---|
| Castle | `castle_government_building_progression.png` | 10 × 10; tiers 1–3, Lv. 1–9 |
| Lumberyard | `lumberyard_production_tier_showcase.png` / `production_buildings_concept_sheet.png` | Use final selected stage-1/2/3 shapes, 6 × 6 |
| Quarry | `quarry_progression_tier_1_and_2.png` / `production_buildings_concept_sheet.png` | 6 × 6; third stage selected later |
| Farm | `farm_production_progression_sheet.png` / `production_buildings_concept_sheet.png` | 6 × 6; wheat output |
| Mine | `mine_production_progression.png` / `production_buildings_concept_sheet.png` | 6 × 6; iron ore output |
| Foundry | `foundry_progression_tiers_of_industry.png` | 6 × 6; three tiers; Iron Ore → Iron |
| Bakery | `bakery_progression_from_hearth_to_prosperity.png` | 6 × 6; three tiers; Wheat → Food |
| Barracks | `a_high_quality_game_ui_infographic_in_the_exact_es.png` | **Later corrected to 10 × 8**; avoid older 6 × 6 versions |
| Stables | `a_polished_game_ui_infographic_in_the_same_medieva.png` | **Later corrected to 10 × 8** |
| Workshop | `workshop_tier_progression.png` | 8 × 8; defense tools |
| Armory | `armory_engineering_building_progression.png` | 8 × 8; siege tools/equipment |
| Wall segments | `wall_segments_defense_progression.png` | Only wall; 2 thick; 3 matching defense tiers |
| Gates | `medieval_gates_defense_progression.png` | Wall-module replacement; 3 tiers |
| Corner Towers | `kingdom_towers_tier_showcase.png` | 3 × 3 corner pieces; do not bake into Wall meshes |
| Moat | `moat_defense_feature_sheet.png` | Deep murky water, 3 units wide, no tiers |
| Watchtower | `watchtower_upgrade_progression.png` | Very tall, 3 × 3; 3 tiers |
| Storehouse | `storehouse_progression_tiers.png` | 5 × 7; Tier 3 adds second storey |
| Marketplace | `open_air_royal_marketplace.png` | **Latest revised final**: gazebo + open-air stalls; 8 × 8; fixed visual |
| Treasury | `treasury_economy_building_progression.png` | 7 × 7; two tiers; polished from first tier |
| Trading Post | `trading_post_economy_building_showcase.png` | Fixed visual, no upgrade levels; grid 8 × 8 is only inferred |
| House | `house_tier_progression_sheet.png` | 3 × 3, three tiers; **no flags** |
| Tavern | `tavern_civic_building_concept_sheet.png` | 5 × 5; fixed appearance, **no flags** |
| Hospital | `hospital_civic_building_evolution.png` | 3 tiers, **no flags**; 6 × 6 inferred from mockup |
| Academy | `a_high_detail_game_asset_concept_sheet_in_a_polish.png` | Two-tier Research image, 10 × 8; ignore unapproved level thresholds |
| Military Camp | `a_high_detail_game_asset_concept_sheet_in_a_polish.png` | Same combined two-tier sheet; 10 × 8 |
| Gardens, Statues, Fountains, Flags | `kingdom_decorations_showcase.png` | Decorative concept references; precise tiles/stats not set |

Older combined Research references also include `research_academy_and_military_camp_sheet.png`, `a_detailed_game_ui_style_infographic_two_rows_of.png`, and `a_polished_game_style_concept_art_sheet_on_a_parch.png`. Use the clearest visual variants for model creation, but **do not copy inconsistent level labels** in generated images into the game data.

**Practical recommendation:** In a real repository, replace generated filenames with stable references such as `Docs/ArtReference/Academy_TierComparison.png`, and maintain a small `ArtManifest.md` mapping each `BuildingDefinition.id` to approved reference art, planned mesh/prefab locations and owner approval status. Preserve originals outside the Unity runtime `Resources` folder.

## 40. 3D asset production checklist

Before calling any image concept a usable Unity building, verify:

- [ ] Model is original and usable from all camera yaw angles (not a 2D projection masquerading as 3D).
- [ ] World-scale dimensions correspond to the approved logical tile footprint.
- [ ] Tier 1/2/3 visuals show clear meaningful structural progress without changing footprint.
- [ ] Shared palette and stylization match approved art references.
- [ ] Roofs and upper-level meshes do not obstruct primary interaction or camera controls unexpectedly.
- [ ] Each unit uses appropriate pivots so 90° rotation and grid snapping are exact.
- [ ] Colliders are intentional and separate from render geometry if necessary.
- [ ] Flag presence/absence rules are followed, especially civic buildings.
- [ ] Building facade/signs identify function even at zoomed-out strategy camera height.
- [ ] Prefab materials use reusable stylized palettes/atlases where feasible.
- [ ] Walls, Gates and Corner Towers join seamlessly at all three tiers.
- [ ] Preview/selection outline and ghost mode render correctly.
- [ ] Reasonable draw calls and LOD settings for many repeated Producers/Houses.

---

# PART XI — IMPLEMENTATION MILESTONES FOR CODEX + UNITY

## 41. Execution philosophy

Each task should create **one testable vertical slice**, with no large speculative rewrite of unimplemented future systems. Codex should inspect the repository first, understand existing Unity version/packages/scene state, and make small commits or clearly scoped change sets. The specification is the rule source; unapproved proposals belong in configurable parameters or the open-decision tracker, not treated as permanent canon.

Do not begin with a full MMO back end or the entire 29-building visual roster. Use grayboxes and placeholder art where necessary to validate geometry and economy before final modeling.

### Milestone A — Foundation: world, camera, grid

**Goal:** A playable, navigable 20 × 20 starter scene with correct surrounding environment and boundaries.

Tasks:

1. Inspect/create Unity project; set version-controlled packages and render pipeline.
2. Implement domain `WorldGrid` with integer cells and world coordinate transforms.
3. Build an editable terrain/ground surface; create 20 × 20 territory and outer nonbuildable landscape.
4. Add scenic mountains, forests and wheat fields; create thick distant fog.
5. Implement free pan/yaw/zoom camera with angle bounds, focus target and boundary clamps.
6. Make the logical grid visible in build/debug modes, not necessarily during ordinary gameplay.
7. Place initial 10 × 10 Castle and 3 × 3 House at tested coordinates.
8. Generate starting 2-thick wooden wall, south Gate and four 3 × 3 wooden corner Towers.
9. Add scene bootstrap and clean startup errors handling.

**Acceptance:** Input feels smooth, camera cannot escape beyond fog, all starter objects fit, 20 × 20 occupancy math matches 148 perimeter cells/143 unoccupied after Castle+House, and there is a reachable 6 × 6 resource-building area.

### Milestone B — Build, select, move and upgrade

**Goal:** The grid acts as a reliable rule system rather than a cosmetic overlay.

Tasks:

1. Definition/catalog model with footprint, category, ID, max level, appearance tier and cap policy.
2. Selection/input raycasting and HUD/panel scaffolding.
3. Placement ghost, valid/invalid feedback, 90° rotation, commit/cancel.
4. Instance ledger with occupancy and unique IDs; unit tests for overlap and borders.
5. Upgrade transition logic from data tables, including appearance boundaries 3→4 and 6→7.
6. Max copies, unique-ownership checks and unlock reasons.
7. Move flow and rollback for ordinary buildings.
8. Short build/upgrade timers only where configured.
9. Starter asset graybox prefabs and a few art models.

**Acceptance:** No overlaps, invalid spending, instance duplication, footprint changes on tier upgrade or copy-cap exploits.

### Milestone C — Six-resource economy and offline behavior

**Goal:** A complete small resource loop.

Tasks:

1. Six-resource inventory/ledger with current and max quantities.
2. Castle-owned initial storage and starter stockpile resolution.
3. Four raw producers, rate multipliers and pause/resume.
4. Bakery and Foundry recipe engine, progress and input reserve policy.
5. Storehouse contribution to capacity and cap schedule.
6. Resource HUD and building panels.
7. Save/load of resource/progress states and offline catch-up.
8. Conservation/no-duplication tests.

**Acceptance:** Output/processing is deterministic, full storage pauses safely, no resource counts go negative, and an offline return cannot erase buildings or consumed/nonconsumed inventories incorrectly.

### Milestone D — Expansion, perimeter and moat

**Goal:** Smooth, safe kingdom growth.

Tasks:

1. Land expansion preview and resource eligibility.
2. Territory boundary update preserving building world positions.
3. Modular regenerated walls and 3 × 3 corner Towers.
4. Gate-slot preservation and matching visual level.
5. Optional shared Fortification Level and single upgrade interaction **[PROPOSED]**.
6. Moat outside perimeter with Gate bridges, if approved/unlocked.
7. Recompute camera/placement boundaries.
8. Tests for expansion rollback and building persistence.

**Acceptance:** A 20→28→36 expansion leaves all existing buildings and inventory intact; perimeter pieces cover the rectangle without gaps, overlaps or mismatched tiers; the fog remains beyond camera bounds.

### Milestone E — Castle/player progression and full build catalog

**Goal:** A player can progress through Castle and player levels and unlock the right content.

Tasks:

1. Player XP and a safe Castle-gated progression rule after owner approval.
2. Castle upgrade resource costs, Player Level requirement, storage adjustments and unlock events.
3. Confirmed Producer `2C+1` cap and Storehouse 0/1/3/5 cap.
4. Proposed processor/House caps only after the owner selects them, otherwise use config test defaults visibly marked as provisional.
5. Unique building checks, building category UI and disabled locked states.
6. Additional building placeables and tier meshes as available.
7. Tutorial objectives and help text.
8. Save migration tests after introducing new definitions.

**Acceptance:** No level deadlocks; building caps update exactly at the intended Castle level; past XP is retained while capped; locked items show precise requirements; all nine normal appearance levels resolve to the correct tier.

### Milestone F — Polish, tests, performance and release-ready slice

**Goal:** A stable, enjoyable and extensible foundational game.

Tasks:

1. UI styling with approved maroon/gold/parchment references and responsive scale.
2. Original mesh import, modeling iteration and tier-appearance polish.
3. SFX, ambience, optional subtle building animations, terrain decoration and lighting.
4. Automated edit-mode and play-mode tests; CLI test runner documentation.
5. Save corruption recovery, migration, interrupted transaction tests.
6. Economy testing at Castle 1/3/6/9 and long offline intervals.
7. Performance tests at 20 × 20, mid-size territory and 100 × 100 stress layout **[proposed maximum]**.
8. First-time user tutorial testing and feedback refinements.

**Acceptance:** Full build→produce→process→upgrade→expand→Castle-level→Storehouse loop is achievable without cheating or waiting through oppressive timers.

## 42. Minimum shippable prototype versus complete Phase 1

### First playable prototype (build this first)

- 20 × 20 starter map and external background with camera/fog boundary.
- Placeholder Castle, House, modular wooden walls/Gate/Towers.
- Grid ghosts, placement/rotation and selection.
- Lumberyard, Quarry, Wood, Stone and Castle storage.
- Starter stockpile, simple building upgrades and one valid expansion.
- Save/load and tests proving initial progression is reachable.

### Phase 1 full target

- All six resources, 4 producers, 2 processors and safe resource/storage economy.
- Storehouse unlocks and scaling ownership rules.
- Player/Castle progression and tier changes.
- Catalog entries, footprints and placeable concepts for remaining buildings, acknowledging that complex **functional** systems are deferred if necessary.
- Additional territory and defenses, Moat and Watchtower visual presence if unlock/balance decisions permit.
- Complete selected UI language and polished visual references progressively replaced with 3D assets.

**Do not artificially turn Phase 1 into a multiplayer game.** Trading Post server commerce, siege engines functioning in real combat and military doctrines can remain future hooks with clear in-game messaging.

## 43. Suggested Codex work-package protocol

For each work package, Codex should:

1. Read `Docs/PHASE 1 DESIGN.md` and report which requirements are **confirmed** vs provisional for the task.
2. Inspect existing project structure and avoid overwriting scenes/prefabs/reusable code.
3. State affected files, dependencies and test approach before major changes.
4. Implement the smallest runnable increment; prefer source changes over undocumented editor-only steps.
5. Run compile/editor/CLI tests actually supported by the local Unity installation.
6. Share observed test results, Unity logs and known limitations; never claim tests were run if they were not.
7. Update the project's implementation checklist and decisions document where a provisional rule was explicitly approved.
8. Keep model/data logic testable without entering Play Mode wherever feasible.

**Example initial implementation request to Codex:**

```text
Read Docs/PHASE 1 DESIGN.md, especially §§8, 10, 30–35, and 41 (Milestone A).
Inspect the Unity project and installed editor version first. Implement only:
(a) a 20×20 logical grid and initial buildable territory,
(b) a flexible strategy camera with pan/yaw/zoom and world/fog bounds,
(c) the starter Castle, House, 2-thick wall, one correctly aligned Gate,
    and four 3×3 corner Towers, using graybox prefabs if needed,
(d) a debug overlay to inspect occupied cells.
Do not implement unapproved resource rates, level thresholds or multiplayer.
Add unit tests for territory geometry and occupancy. Run available tests
and report the results plus any Unity editor steps I must perform.
```

**Example subsequent request:**

```text
Using the existing architecture and PHASE 1 DESIGN.md, implement the
confirmed Producer copy cap (2*CastleLevel+1 per type), three-tier
appearance rules for nine-level ordinary buildings, and the Storehouse
cap 0/1/3/5. Data-define other proposed copy limits rather than hardcoding
them. Add placement/copy-limit unit tests and visible UI error reasons.
```

## 44. Build/test automation and repo hygiene

- Place Unity project under version control; exclude `Library/`, `Temp/`, `Obj/`, build output and local caches from Git as appropriate.
- Track `ProjectSettings/`, `Packages/manifest.json`, source assets with `.meta` files and all custom game scripts/data.
- Use a documented Unity CLI editor path and commands **derived from the actual environment**, not guessed flags.
- Separate EditMode (pure model/rules) tests from PlayMode (camera, raycasts, visual prefab replacement) tests.
- Keep generated artifacts or reference art separate from scripts and gameplay data.
- Prefer deterministic fixtures with known RNG seeds if randomized events later appear.
- Use a Unity validation scene for all asset footprints and wall joins.

---

# PART XII — ACCEPTANCE TESTS AND BALANCE CHECKS

## 45. Deterministic rule tests

### 45.1 Building cap test matrix

- `C=1` ⇒ every Production type cap `3`; four combined max `12`.
- `C=2` ⇒ each Production cap `5`.
- `C=9` ⇒ each Production cap `19`; combined max `76`.
- Storehouse `C=1` ⇒ `0`; `C=2` ⇒ `1`; `C=3` ⇒ `1`; `C=4` ⇒ `3`; `C=6` ⇒ `3`; `C=7` ⇒ `5`; `C=9` ⇒ `5`.
- Attempting to place a second Barracks/Treasury/Academy/other confirmed unique must fail without spending resources.
- Provisional House and processor cap tests must read their configured rule, never assume a final hard-coded number.
- A previously placed building remains owned when caps increase; upgrading the Castle never removes buildings to enforce a newly evaluated cap.

### 45.2 Appearance-tier tests

- For a normal building with level `L=1,2,3`, appearance Tier 1.
- `L=4,5,6`, Tier 2.
- `L=7,8,9`, Tier 3.
- Upgrading from 3→4 and 6→7 changes prefab/visual; 1→2, 2→3, 4→5, etc. do not.
- A fixed-appearance Marketplace or Tavern preserves the exact same model as its level changes.
- A Trading Post/Moat has no upgrade transaction at all.
- A two-tier Academy/Military Camp/Treasury maps levels according to an explicit approved data table; do not assume 3-tier formula.
- Footprint/anchor/collider ground cells remain unchanged after every tier change.

### 45.3 Geometry tests

- 20 × 20 plot has 400 tiles, 148 perimeter occupancy, 252 non-perimeter cells.
- Initial Castle and House account for 109 of the interior cells, leaving 143 unoccupied.
- Exactly four 3 × 3 Corner Towers occupy outer corners.
- Straight walls are 2 tiles thick; there are 28 2 × 2 slots around a 20 × 20 square (Gate replaces one).
- The Gate is aligned to an actual 2 × 2 slot at `x=9..10, y=18..19` in the proposed starter layout.
- The suggested Castle/House positions do not overlap wall/tower cells.
- Two non-overlapping 6 × 6 producer slots exist at `x=12..17, y=3..8` and `x=12..17, y=9..14`.
- Rotation of a 5 × 7 Storehouse yields exactly 7 × 5 and never loses/duplicates cells.
- No building may cross the locked territory boundary.
- Expanded `N=28` perimeter has 44 module positions, 4 Towers, 212 occupied defense tiles.
- Expanded `N=100` has 188 module positions, 4 Towers and 788 occupied defense tiles.
- A 3-unit Moat ring stays outside the perimeter and generates crossing at each actual Gate if that convention is approved.

### 45.4 Economy tests

- Wood and Stone deposit directly into inventory from their respective producers.
- Wheat does not become Food except through the Bakery processing transaction.
- Iron Ore does not become Iron except through the Foundry transaction.
- No resource quantity becomes negative, NaN or infinite.
- Insufficient input pauses the processor without destroying reserved resources.
- Storage saturation never destroys existing resources.
- Pausing and resuming producers preserves rates/progress as configured.
- Upgrade changes the effective production rate; UI value matches underlying simulation.
- Offline catch-up respects both raw production and processor input/output dependencies.
- Running simulation for 60 minutes continuously vs. simulating 60 minutes of elapsed offline time gives equivalent results within documented rounding tolerances.
- Interrupting during save or conversion does not duplicate outputs or permanently lose purchased buildings.
- Clock rewind does not produce negative inventory or reverse completed upgrades.

### 45.5 Progression and unlock tests

- Player Level and Castle Level dependency never creates an impossible mutual lock.
- XP accumulated at the cap remains banked under the proposed player-level ceiling scheme.
- Upgrade eligibility reasons distinguish Player Level, Castle Level, materials and other unlock rules.
- Castle Lv. 2 unlocks the first Storehouse even if Castle Tier 1 itself began at Lv. 1.
- Castle Lv. 4 allows up to three Storehouses; Castle Lv. 7 up to five.
- The Treasury does **not** unlock merely because the Castle entered a level if a separately configured Player Level threshold is required.
- Player progression remains stable after save/load or changing locale/timezone.

### 45.6 Camera/UI tests

- Camera can pan, zoom and yaw without passing beyond authorized fog bounds.
- Bound clamp works at narrow and wide zoom and extreme allowed pitch/yaw angles.
- Pointer interaction over UI never places a building behind the menu.
- Placement ghost shows the correct rotated footprint and validity reason.
- Canvas layout remains readable at target screen sizes; text remains legible on dark/gold surfaces.
- Returning to the kingdom after prolonged absence shows the same structures and ownership.

## 46. Playtest metrics — targets to define, not fabricated requirements

Measure:

- Time until the player can afford/place the first Lumberyard and Quarry.
- Time until the first successful 20→28 expansion.
- Time until processing a first Food and Iron output.
- Time until first Castle upgrade and first Storehouse.
- Frequency of `Insufficient resource`, `No valid space` and `Storage full` states.
- Number of meaningful placement/upgrade choices per typical 20–40-minute session.
- Whether players understand tier-based appearance changes.
- Whether a returning user after 7 or 30 days can resume with no recovery work.
- Performance and frame pacing for few vs. many producer meshes at target zoom levels.

Earlier high-level game design suggested 20–40-minute satisfying sessions and an absence-safe return after 30 days; these are **design validation goals**, not production benchmarks already demonstrated.

## 47. Risks and mitigations

| Risk | Severity | Mitigation |
|---|---|---|
| Starter Castle blocks all 6 × 6 producer rectangles | Critical | Use verified offset starter layout; automated placement geometry tests |
| No initial Wood/Stone prevents first producers | Critical | Approved starter stash or first-producer tutorial grant |
| Castle/Player Level circular lock | Critical | Explicit XP ceiling and upgrade prerequisites; reachability tests |
| 2 × 2 Gate straddles wall sockets | High | Choose one whole wall module, coordinates aligned to `x=3+2k` |
| Generated art grid and labels contradict final rules | High | Gameplay data overrides art; approved manifest with canonical dimensions |
| Too many raw producers overwhelm processing | Medium | Data-driven throughput ratios, simulation and balance tests |
| Trading Post/Treasury implemented as misleading nonfunctional content | Medium | Mark future features as unavailable or define their Phase 1 roles explicitly |
| Offline simulation duplicates/loses resources | High | Single deterministic economy engine, transactional conversion, persistence tests |
| Expanding perimeter deletes/moves active buildings | Critical | Stable world grid, keep ordinary building coordinates, transactional perimeter rebuild |
| At final capacity, thousands of prefabs cause poor performance | High | Profiling, LOD, instancing, pooled props, simple simulation independent of visuals |
| Asset reference taken too literally from protected original | High | Original modeling, heraldry and iconography; legal/art review before public release |
| Unapproved proposals quietly become hardcoded rules | High | Status tags, explicit config table and decision log |
| Scope bloats into live-service/MMO work | High | Milestone slicing and deferred-system boundaries |

---

# PART XIII — UNRESOLVED DESIGN QUESTIONS AND DECISION LEDGER

## 48. High-priority open decisions before implementation balancing

**P0 — Resolve before a meaningful first playable economy:**

1. **Starter inventory:** Exact Wood/Stone initial quantities or free first-producer grants; ensure starter Castle can fund the opening loop.
2. **First expansion:** Approve the 8-tiles-per-side-length proposal and the Castle-level territory max schedule, or supply a different rule. Set expansion material costs.
3. **Producer output rates:** Base rate per level, upgrade multipliers, costs and build times.
4. **Processing recipes:** Precise Wheat→Food and Iron Ore→Iron ratios, processing time and input reserve behavior.
5. **Storage:** Castle base capacity, Storehouse contribution per level, shared vs specialized inventory, and how full production pauses.
6. **Game start placement:** Approve an offset Castle/House/Gate layout (not a centered Castle that blocks early 6 × 6 placement), plus the gate's exact intended side/entrance.

**P1 — Resolve for full progression/build catalog:**

7. **Processing caps:** Accept or replace `ceil(C/2)` Bakery/Foundry count formula.
8. **Housing caps and population:** Accept or replace `2C+1` House count formula; define population capacity by House level and whether workers exist in Phase 1.
9. **Player XP curve:** Confirm proposed thresholds `4,9,15,22,30,39,49,60`, XP sources/values, and how the Castle gates level ceilings.
10. **Fortification upgrades:** One global wall/Gate/corner Tower Fortification Level vs. individually leveled segments.
11. **Gate cap:** Choose maximum Gates by Castle tier (1/2/3 was proposed) or by other rules.
12. **Building unlock levels:** Approve or replace the proposed Castle-level unlock roadmap.
13. **Treasury:** Player Level threshold, level count, two-tier appearance threshold and concrete economic function without introducing an unapproved seventh resource.
14. **Two-tier Research buildings:** Total gameplay levels and exact Tier 1→2 breakpoints for Academy and Military Camp. Previous artwork labels conflict; owner decision required.
15. **Marketplace and Tavern:** Confirm level caps (suggest 9 as general convention) and what their upgrades mechanically improve despite fixed art.
16. **Tavern / Trading Post unique count:** One copy each was suggested but not explicitly committed.
17. **Trading Post and Hospital footprint:** Trading Post 8 × 8 and Hospital 6 × 6 are currently image-derived, not owner-verified.
18. **Moat location:** Confirm it consumes no buildable interior area, and decide its Castle-level unlock (Lv. 5 proposed).

**P2 — Can be deferred beyond the first prototype:**

19. Decoration sizes/costs/prosperity bonuses and potential copy limits.
20. Road/path visuals, road adjacency and villager walkability.
21. Academy research tree, Military Camp doctrine tables, military recruitment/production and tool catalogs.
22. Internal Marketplace exchange formulas and external Trading Post server workflows.
23. Hospital medical mechanics and Watchtower scouting effects.
24. Exact font, UI color hex codes, icon pack, audio palette and visual theme tokens.
25. Choice of premium game vs. strictly cosmetic-only monetization.
26. Endgame player-level/prestige design after Castle Lv. 9.
27. Final location/shape of fog boundaries, max terrain size and art production pipeline.

## 49. Confirmed decision digest

| Topic | Final confirmed decision |
|---|---|
| Main design target | 3D original medieval kingdom building; no pay-to-win or punishing idle mechanics |
| Camera inspiration | Manor Lords-like free pan/zoom/rotation; **grid-snapped construction only** |
| Art/UI | Stylized original Goodgame Empire-like medieval charm; dark brown, maroon ribbons, gold, parchment UI from selected Castle sheet |
| Main resources | Exactly Wood, Wheat, Stone, Iron Ore, Food, Iron as named Phase 1 materials |
| Resource processing | Wheat→Food at Bakery; Iron Ore→Iron at Foundry; Wood/Stone used directly |
| Standard appearance | Three tiers of three levels each (Lv. 1–3, 4–6, 7–9) for normal nine-level buildings |
| Castle | 10 × 10; one; Lv. 1–9; 3-tier art |
| Production | Lumberyard/Quarry/Farm/Mine all 6 × 6 and 3-tier |
| Processing | Foundry/Bakery both 6 × 6 and 3-tier |
| Military | Barracks/Stables both **10 × 8** and 3-tier |
| Engineering | Workshop/Armory both **8 × 8** and 3-tier |
| Defense walls | Straight wall portion only, 2 thick, three matched wooden/plain-stone/polished-stone tiers |
| Defense towers | Corner Towers are separate **3 × 3** modules |
| Gates | Replace wall segments, not freestanding ordinary grid buildings |
| Watchtower | Super tall, 3 × 3, one per kingdom, three tiers |
| Moat | 3 wide, whole perimeter, deep murky dangerous water, no tiers |
| Storehouse | 5 × 7; Tier 3 gets a second storey; unlocks Castle Lv. 2; caps 0/1/3/5 by Castle levels |
| Marketplace | 8 × 8; levels but fixed look; open-air central red-tiled gazebo and stalls |
| Treasury | 7 × 7; two already-polished-to-grander visual tiers; Player-Level-gated |
| Trading Post | No levels or tiers, constant polished look, player-trading unlock |
| House | 3 × 3; thatch→wood-shingle→two-storey red tile; **no flags** |
| Tavern | 5 × 5; levels with same polished appearance; **no flags** |
| Hospital | Three tiers; **no flags**; only one copy |
| Research | Academy/Military Camp are **10 × 8**, two appearance tiers |
| Decorations | Gardens, Statues, Fountains, Flags in roster |
| Removed | **No Church, no Grand Vault** |
| Initial settlement | 20 × 20, Lv. 1 Castle + walls/Gate/Towers + one Lv. 1 House |
| Outside world | Mountains, forests, wheat fields, then thick fog hard camera boundary |
| Producer capacity | Max **3 each** at Castle 1; **+2 per type** at each additional Castle level |
| Unique structures | Barracks, Armory, Workshop, Stables, Treasury, Marketplace, Academy, Military Camp, Hospital, Watchtower max **one** |
| Castle/player levels | Reciprocally gate advancement; Castle upgrade requirements ramp upward instead of fixed player-level steps |

## 50. Owner approval checklist for provisional rules

Use this small checklist as a decision document alongside the spec; check boxes only after discussing/approving each rule.

- [ ] Production processor count `ceil(C/2)` per type.
- [ ] House cap `2C+1` and population capacity formula.
- [ ] Land expansion `20+8n`, max `28+8C`, symmetric expansion.
- [ ] Starter Castle offset/world coordinates and Gate side/alignment.
- [ ] Castle-gated Player Level ceilings and milestone thresholds.
- [ ] Global Fortification Level shared by Walls/Gates/Corner Towers.
- [ ] Gate cap 1/2/3 by Castle tier.
- [ ] Moat Castle Lv. 5 unlock and auto-generated bridges.
- [ ] Trading Post 8 × 8, Hospital 6 × 6 as actual footprints.
- [ ] One Tavern and one Trading Post per kingdom.
- [ ] Research Academy and Military Camp two-tier level boundaries.
- [ ] Treasury levels, tier boundary, Player Level threshold and function.
- [ ] Raw production rates, processing recipe yields, storage capacities and upgrade costs.
- [ ] Decorative tile sizes, civic/prosperity formulas and road rules.
- [ ] Target Unity version, renderer, UI font/color tokens and build/test commands.

---

# PART XIV — NEXT ACTIONS AND IMPLEMENTATION ORDER

## 51. Immediate handoff to Codex

Start with the **geometry- and data-correct playable skeleton** rather than detailed models:

1. Add this document to `Docs/PHASE 1 DESIGN.md` in the Unity repository.
2. Inspect the current Unity version/project; set up test assemblies and Git ignore patterns.
3. Implement a 20 × 20 grid, camera and hard level boundary.
4. Generate the starter perimeter with exact corner towers, 2-wide walls and a correctly aligned Gate.
5. Use grid-aligned graybox Castle and House prefabs, plus two test 6 × 6 producer footprint slots.
6. Implement build ghost, placement, rotation and selection; verify the 148/252/143 starter-area math automatically.
7. Implement basic Wood/Stone production, Castle inventory and starter resources.
8. Allow one safe expansion and demonstrate first Castle upgrade/storehouse progression.
9. Add the remaining raw/procesing resources and offline production.
10. Progressively replace grayboxes with original tiered 3D assets following the image manifest.

**Primary measure of success:** A player can build and develop a beautiful 3D kingdom at their own pace, leave without punishment, return safely, and progress through a legible economy without being forced to purchase advantages or idle through needlessly long delays.

---

## Appendix A — Glossary

| Term | Meaning |
|---|---|
| **Player Level** | Personal XP-based progression state; next Castle upgrade requirement is tied to it |
| **Castle Level** | Central kingdom development level, 1–9 |
| **Appearance Tier** | Visual style stage; standard buildings have three tiers of three levels each |
| **Footprint** | Integer width × height of occupied grid tiles, independent of mesh overhang |
| **Building Definition** | Static data describing one building type |
| **Building Instance** | One owned structure with unique ID, position, level and state |
| **Ownership cap** | Maximum permitted copy count, separate from available physical tile space |
| **Perimeter module** | Modular Wall or replacement Gate slot on the fortified boundary |
| **Corner Tower** | Dedicated 3 × 3 fortification piece joining two walls at a corner |
| **Watchtower** | Separate single-copy tall 3 × 3 surveillance building inside kingdom |
| **Moat** | One continuous 3-wide water obstacle surrounding the active perimeter |
| **Fortification Level** | Suggested single level for the whole perimeter; still proposed |
| **Raw producer** | Lumberyard/Quarry/Farm/Mine producing primary resources |
| **Processor** | Bakery/Foundry converting raw goods to Food/Iron |
| **Resource ledger** | Logical six-resource inventory and validated transaction record |
| **Offline catch-up** | Applying elapsed-time simulation on return without running rendered world in background |
| **Unlock** | Requirement permitting a building/category/upgrade, separate from copy cap and affordability |
| **Castle tier** | Castle's own visual tier: Level 1–3 / 4–6 / 7–9 |

## Appendix B — Mathematical reference card

```text
# CONFIRMED
C ∈ {1,...,9}
productionMaxPerType(C)  = 2C + 1
productionMaxAllFour(C) = 8C + 4

storehouseMax(C) = 0  if C = 1
                 = 1  if 2 ≤ C ≤ 3
                 = 3  if 4 ≤ C ≤ 6
                 = 5  if 7 ≤ C ≤ 9

standardVisualTier(L) = floor((L - 1) / 3) + 1
  for standard 9-level / 3-tier buildings, 1 ≤ L ≤ 9

# PROPOSED
processorsMaxPerType(C) = ceil(C / 2)
houseMax(C)             = 2C + 1
expansionSide(n)        = 20 + 8n
maxTerritorySide(C)     = 28 + 8C

# PROPOSED: even square territory / 2×2 wall module layout
wallModules(N)          = 2(N - 6)
cornerTowers(N)         = 4
fortificationTiles(N)   = 8N - 12
interiorTiles(N)        = N² - (8N - 12)

# PROPOSED: production balance placeholders
rawRate = baseRate × levelMultiplier × researchMultiplier
storageCapacity(resource) = CastleCapacity(resource)
                           + Σ StorehouseContribution(resource, level)
                           + optionalResearchBonus(resource)
```

## Appendix C — Clarifications to earlier drafts

1. The initial research and engineering catalog contained early concept footprints; **the most recent owner dimensions take precedence** (notably Military **10 × 8**, Engineering **8 × 8**, Castle **10 × 10**, Production/Processing **6 × 6**).
2. No Church and no Grand Vault. The Civic category is **House, Tavern, Hospital** only.
3. The finalized Marketplace is the **open-air gazebo and stalls**, superseding the earlier palace-like enclosed market structure.
4. Academy/Military Camp are **two-tier**, not 3-tier buildings; previously generated level-range captions disagree and must not be taken as canonical.
5. The Castle's original refined reference is its Tier 3 style; previous thumbnail text stating an older 8 × 8 footprint is superseded by the confirmed **10 × 10**.
6. Trading Post and Hospital grid dimensions used in mockups may still need direct owner confirmation.
7. The first Storehouse is **not available at Castle Lv. 1**; it unlocks at Castle Lv. 2, despite Tier 1's permitted total of one.
8. Player-level milestone numbers, Houses/processor formulas, territory expansion increments and global Fortification Level are **assistant proposals**, not final owner decisions.
9. A starter Gate must occupy one aligned 2 × 2 wall module. The corrected proposed south Gate slot is `x=9..10, y=18..19`, not a misaligned half-module placement.
10. **Gold/coins were not included in the user's Phase 1 six-resource list.** Treasury/commerce mechanics must not introduce an unapproved seventh resource.
11. The 20 × 20 starter's correct area computation under this modular perimeter scheme is 148 defense cells, 252 remaining interior cells, 143 initially unoccupied after Castle+House. These figures are derived from the precise corner/wall modeling assumption, not a guarantee that all 143 free tiles are contiguous.

---

## Appendix D — Verified example 20 × 20 starter layout

The diagram below is an **illustrative [PROPOSED]** exact grid occupancy plan, generated from the rectangles in §8.2 and validated for overlaps. The `L` and `Q` rectangles are **available future placement zones**, not structures that exist at spawn.

```text
      01234567890123456789
  0  TTTWWWWWWWWWWWWWWTTT
  1  TTTWWWWWWWWWWWWWWTTT
  2  TTT..............TTT
  3  WWCCCCCCCCCCLLLLLLWW
  4  WWCCCCCCCCCCLLLLLLWW
  5  WWCCCCCCCCCCLLLLLLWW
  6  WWCCCCCCCCCCLLLLLLWW
  7  WWCCCCCCCCCCLLLLLLWW
  8  WWCCCCCCCCCCLLLLLLWW
  9  WWCCCCCCCCCCQQQQQQWW
 10  WWCCCCCCCCCCQQQQQQWW
 11  WWCCCCCCCCCCQQQQQQWW
 12  WWCCCCCCCCCCQQQQQQWW
 13  WW..........QQQQQQWW
 14  WW.HHH......QQQQQQWW
 15  WW.HHH............WW
 16  WW.HHH............WW
 17  TTT..............TTT
 18  TTTWWWWWWGGWWWWWWTTT
 19  TTTWWWWWWGGWWWWWWTTT
```

Legend: `T` = 3 × 3 Corner Tower; `W` = 2-thick Wall; `G` = correctly aligned 2 × 2 Gate; `C` = Level 1 Castle 10 × 10; `H` = initial 3 × 3 House; `L` = optional 6 × 6 Lumberyard slot; `Q` = optional 6 × 6 Quarry slot; `.` = currently unoccupied tile.

- **On initial spawn, L and Q remain empty**; initial non-wall occupancy is only Castle and House.
- After placing both example producers, occupied tiles would be `148 + 100 + 9 + 36 + 36 = 329`, leaving **71** unoccupied tiles, though they are not all in one contiguous region.
- The Gate at x = 9–10 and y = 18–19 occupies the fourth 2 × 2 south-wall module. It does **not** overlap the two adjoining wall modules.
- Entry paths and door facings must be checked against the actual 3D Castle mesh; no gameplay-critical pathfinding has been approved for Phase 1.

---

**End of PHASE 1 DESIGN — v1.0 working specification.**  
**The next step is approval of the P0 unresolved economy/layout decisions, then Milestone A in Unity.**
