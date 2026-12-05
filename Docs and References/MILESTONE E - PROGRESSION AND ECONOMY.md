# Kingdoms Unbound — Milestone E progression and economy

The timing schedule covers the playable Phase 1 catalog, including the Academy, Military Camp, and four ornaments. The build includes XP, Castle progression, tutorial and repeatable quests, copy limits, Coins, taxes, Marketplace purchases, and public order.

## 1. Starting kingdom

- Start at Player Level 1 with 0 XP and Castle Level 1. Start with 720 Wood, 580 Stone, and zero of every other material.
- The 26×24 interior starts with a Castle, one House, Walls, four corner Towers, and a single movable Gate. There is space to add all four raw producers and the first Storehouse.
- Buildings occupy land and use construction slots from the moment work begins. A newly completed building becomes operational at Level 1. Temporary placement previews do not reserve anything.
- Castle Level gates building access, land-independent copy limits, and Player Level ceilings. Player Level gates Castle upgrades, construction slots, and the Treasury. The first Storehouse is available at Castle Level 2.
- The player starts with two construction slots and unlocks two more at levels 15, 30, 45, and 60 for a maximum of ten. A grouped defense job uses one slot. The construction list shows up to three slots at once, with scrolling for the rest.

## 2. Final construction and upgrade schedule

All durations are in seconds. Upgrade columns are the **target** building level. A schedule applies to every building row that names it.

| Schedule | Lv. 2 | Lv. 3 | Lv. 4 | Lv. 5 | Lv. 6 | Lv. 7 | Lv. 8 | Lv. 9 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Standard | 10 | 12 | 18 | 20 | 24 | 30 | 36 | 45 |
| Castle | 20 | 30 | 45 | 55 | 65 | 80 | 100 | 120 |
| Military | 20 | 25 | 35 | 40 | 50 | 60 | 75 | 90 |
| Wall, full segment | 1 | 1.25 | 1.5 | 1.75 | 2 | 2.25 | 2.5 | 2.75 |
| Wall, half segment | 0.5 | 0.625 | 0.75 | 0.875 | 1 | 1.125 | 1.25 | 1.375 |
| Corner Tower | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
| Gate | 10 | 12 | 16 | 20 | 24 | 28 | 34 | 40 |

### Buildings in the Unity catalog

Costs below are Level 1 Wood and Stone. The Castle and starting fortifications are preplaced. The nominal Gate price and duration describe the asset’s configured work. Moving the single Gate is free and immediate.

| Building | Build time | Upgrade schedule | Wood / Stone |
|---|---:|---|---:|
| Castle | Preplaced | Castle | 0 / 0 |
| House | 4 | Standard | 18 / 8 |
| Lumberyard | 5 | Standard | 32 / 16 |
| Stone Quarry | 5 | Standard | 28 / 20 |
| Wheat Farm | 7 | Standard | 34 / 14 |
| Iron Mine | 8 | Standard | 36 / 28 |
| Bakery | 10 | Standard | 32 / 22 |
| Foundry | 12 | Standard | 38 / 34 |
| Storehouse | 15 | Standard | 30 / 25 |
| Barracks | 35 | Military | 50 / 35 |
| Stables | 40 | Military | 54 / 38 |
| Workshop | 25 | Standard | 48 / 32 |
| Armory | 35 | Military | 60 / 44 |
| Watchtower | 18 | Standard | 42 / 34 |
| Marketplace | 25 | Standard | 52 / 38 |
| Treasury | 35 | Standard | 65 / 54 |
| Tavern | 15 | Standard | 36 / 24 |
| Hospital | 22 | Standard | 44 / 34 |
| Trading Post (preview) | 30 | — | 55 / 40 |
| Wall, full segment | 1 per piece | Wall, full segment | 6 / 4 per piece |
| Wall, half segment | 0.5 per piece | Wall, half segment | 3 / 2 per piece |
| Corner Tower | 3 per piece | Corner Tower | 18 / 12 per piece |
| Gate | 4 nominal | Gate | 20 / 14 nominal |
| Moat | 0.25 per tile | — | 1 / 1 per tile |

### Research buildings and ornaments

Academy and Military Camp share the Military upgrade schedule. Ornament placement is immediate.

| Building or ornament | Build time | Upgrade schedule | Wood / Stone | Footprint |
|---|---:|---|---:|---|
| Academy | 40 | Military | 64 / 50 | 10×8 |
| Military Camp | 40 | Military | 66 / 52 | 10×8 |
| Garden | 0 | — | 12 / 6 | 2×2 |
| Statue | 0 | — | 4 / 16 | 2×2 |
| Fountain | 0 | — | 12 / 22 | 3×3 |
| Flag ornament | 0 | — | 8 / 4 | 1×1 |

- Standard three-tier buildings use appearance tiers at levels 1, 4, and 7. Marketplace and Tavern have nine levels with one appearance. Treasury, Academy, and Military Camp use two appearances with Tier 2 at Level 5 for this pass. Moat, Trading Post, and ornaments have a single level.
- Regular upgrade costs use Wood `8 + 3 × (target level − 1)` and Stone `5 + 2 × (target level − 1)`. The Castle uses base costs of 26 Wood and 18 Stone in the same formula. Defense upgrades sum the configured per-piece costs.
- Buildings and upgrades complete offline. Work already started retains its quoted duration, finish time, and resources paid.
- Walls upgrade together. Corner Towers upgrade together in a separate job. Gate upgrades separately. A new perimeter prices each new Wall and Tower at the current completed level for its group, including the build and intervening upgrade work.
- The player draws their own perimeter. Towers are generated at turns, and the single Gate moves to a valid wall span. Accepted extensions make land available when construction begins. With a Moat, the expansion quote also includes the newly added moat tiles, and the bridge follows the Gate. A new Moat around the starter layout covers 408 tiles and takes 102s.

## 3. Player XP and Castle progression

XP is cumulative and preserved when the player reaches the current Castle ceiling. The earned level is the highest level whose threshold fits the player’s XP. The effective level is the earned level capped by the current Castle. Banked XP applies immediately when the Castle upgrade finishes.

`XP required for Player Level L = 25 × (L − 1)² + 75 × (L − 1)`

The step from Level `L` to `L + 1` is `50 × (L + 1)` XP. The first three levels start at 0, 100, and 250 total XP. This formula covers every level, including levels beyond 60 once the Castle reaches Level 9.

| Current Castle | Player Level ceiling | Total XP at ceiling | Next Castle | Wood / Stone | Upgrade time |
|---:|---:|---:|---:|---:|---:|
| 1 | 4 | 450 | 2 | 29 / 20 | 20s |
| 2 | 9 | 2,200 | 3 | 32 / 22 | 30s |
| 3 | 15 | 5,950 | 4 | 35 / 24 | 45s |
| 4 | 22 | 12,600 | 5 | 38 / 26 | 55s |
| 5 | 30 | 23,200 | 6 | 41 / 28 | 65s |
| 6 | 39 | 38,950 | 7 | 44 / 30 | 80s |
| 7 | 49 | 61,200 | 8 | 47 / 32 | 100s |
| 8 | 60 | 91,450 | 9 | 50 / 34 | 120s |
| 9 | Open-ended | Formula above | — | — | — |

- The player can begin the next Castle upgrade at the **current** Castle’s ceiling if they have the materials and a construction slot. No task required to reach that ceiling depends on a building or feature unlocked by the next Castle.
- Quest rewards are the Milestone E source of XP. Ordinary production ticks, placing or moving an ornament, and cancelling work grant no XP by themselves.
- Completion awards XP once per quest instance. The progress HUD shows current XP, the next Player Level threshold, and Castle requirements when capped.
- Treasury access begins at effective **Player Level 25**, which requires 16,200 XP. Castle Level 5 is the first Castle that can accommodate that Player Level.

## 4. Quests

### Tutorial through Player Level 3

| Quest | Objective | XP | Result from a fresh save |
|---|---|---:|---|
| Establish Supplies | Complete one Lumberyard and one Stone Quarry | 100 | Player Level 2 |
| Diversify Production | Complete one Wheat Farm and one Iron Mine | 150 | Player Level 3 and repeatable quests |

The tutorial can explain placement, resource icons, timers, and how to open Building Info as each need arises. A completed building already owned counts toward its tutorial requirement. The Castle and starter House count as the settlement’s existing basic buildings. Storehouse comes after the tutorial and the first Castle upgrade.

### Medium and hard quests from Player Level 3

| Difficulty | Reward | Example objectives |
|---|---|---|
| Medium | Half of the next Player Level’s XP step, fixed when accepted | Produce 120 Wood or Stone after acceptance; complete two producer upgrades; process 12 Food or Iron; place a Storehouse once available |
| Hard | One full next-level XP step, fixed when accepted | Produce 120 Wood and 120 Stone; complete a valid territory expansion and two building upgrades; produce 30 Food and 30 Iron |

- Show a choice of quests and track one selected objective at a time. The player can switch objectives without spending Coins or materials. Unique milestones reward XP once per kingdom. Renewable quests require new work since acceptance and can be offered again.
- At Player Level 3, two medium quests or one hard quest award the 200 XP needed for Level 4. Gathering or upgrading existing producers can complete those quests at Castle Level 1. Continue offering a gathering or production route at every Castle ceiling.
- Offer objectives that match unlocked buildings, available features, and playable terrain. The quest journal shows progress, reward, and any prerequisite. Save accepted quest IDs, progress counters, earned rewards, and completed tutorial steps.
- Production and construction completions can advance accepted quests offline. Count elapsed-time conditions only while their target is satisfied. Validate reward eligibility at completion and commit quest completion and the XP grant together.

## 5. Unlock roadmap and copy limits

| Unlock | Buildings and progression |
|---|---|
| Castle Lv. 1 | Castle, House, four raw producers, Bakery, Foundry, Walls, Corner Towers, Gate, Moat, and the four ornaments in Decorations. |
| Castle Lv. 2 | Storehouse, Barracks, and Tavern |
| Castle Lv. 3 | Stables, Workshop, Watchtower, Marketplace, and Academy |
| Castle Lv. 4 | Armory, Hospital, and Military Camp. Storehouse limit rises to three. |
| Castle Lv. 5 | Trading Post preview in Economy, with placement available once multiplayer trading is implemented. Player Level 25 becomes reachable, enabling the Treasury. |
| Player Lv. 25 | One Treasury. Completing it activates Coins and tax collection. |
| Castle Lv. 6 | Next capacity and production-building limit increases |
| Castle Lv. 7 | Storehouse limit rises to five. Castle reaches its third appearance tier. |
| Castle Lv. 8 | Next capacity and production-building limit increases |
| Castle Lv. 9 | Maximum Castle, material building limits, and Castle tax multiplier. Player Level ceiling opens. |

Watchtower is in Defenses. Workshop and Armory are in Engineering. Storehouse, Marketplace, Treasury, and Trading Post are in Economy. Tavern and Hospital are in Civic. Academy and Military Camp are in Research. Trading Post multiplayer trading, military recruitment and siege tools, healing, surveillance, and the research tree need their own implementation. Placeable buildings expose only the mechanics currently supported by their feature.

| Castle Lv. | Each raw producer | Houses | Each processor | Storehouses |
|---:|---:|---:|---:|---:|
| 1 | 3 | 3 | 1 | 0 |
| 2 | 5 | 5 | 1 | 1 |
| 3 | 7 | 7 | 2 | 1 |
| 4 | 9 | 9 | 2 | 3 |
| 5 | 11 | 11 | 3 | 3 |
| 6 | 13 | 13 | 3 | 3 |
| 7 | 15 | 15 | 4 | 5 |
| 8 | 17 | 17 | 4 | 5 |
| 9 | 19 | 19 | 5 | 5 |

Milestone E formulas use `2 × Castle Level + 1` for each raw producer and for Houses, and `ceil(Castle Level / 2)` for each processor. The new limits preserve existing instances and count active construction toward ownership.

Castle, Barracks, Stables, Workshop, Armory, Watchtower, Marketplace, Treasury, Tavern, Hospital, Academy, Military Camp, and Trading Post are unique. The Gate and Moat are kingdom-wide features with a single instance each. Walls and Corner Towers follow the perimeter. Ornament placement is bounded by available land, with a shared cap on their public-order bonus.

## 6. Materials, storage and processing

The six materials are Wood, Stone, Wheat, Iron Ore, Food, and Iron. Wood and Stone pay for current buildings, upgrades, and defenses. Wheat and Iron Ore feed the processing recipes. Food and Iron remain available for later recruitment and equipment uses.

| Building | Level 1 production or recipe | Base cycle |
|---|---|---:|
| Lumberyard | 2 Wood | 5s |
| Stone Quarry | 2 Stone | 6s |
| Wheat Farm | 3 Wheat | 8s |
| Iron Mine | 3 Iron Ore | 9s |
| Bakery | 3 Wheat → 1 Food | 12s |
| Foundry | 3 Iron Ore → 1 Iron | 15s |

- Output per batch is the Level 1 output plus `building level − 1`. Base cycle times and recipe input amounts are fixed. Public order will adjust production speed as specified below.
- The Castle contributes `1,000 + 250 × (Castle Level − 1)` capacity **per material**. Each completed Storehouse adds `2,500 + 625 × (Storehouse Level − 1)` per material. The kingdom pools all contributions. A Castle or Storehouse upgrade applies its increase on completion.
- A raw producer fills the remaining material capacity and then pauses. A processor only starts or completes a batch when the full output fits in storage and under its configured output limit. Full storage and other pauses preserve the accrued batch progress. Construction and upgrades pause an affected material producer until completion.
- The Bakery and Foundry each have a configurable **production limit** on the total kingdom stock of their finished resource, and a **reserve limit** for how much input stays untouched. The reserve is respected by that specific processor when multiple processors share the kingdom’s stock.

| Processor control | Starting value | Allowed range at processor Level `L` |
|---|---:|---|
| Output stock limit | 40 | `0 … 80 + 40 × (L − 1)` |
| Input reserve | 10 | `1 … 20 + 10 × (L − 1)` |

A batch commits inputs and outputs together. A Bakery with a 10 Wheat reserve and 12 Wheat in stock waits, since its recipe needs 3 Wheat. Two batches at the same time cannot spend the same ingredients. Manual pause and limits persist across saves, and upgrades raise the allowed ceilings while preserving the player’s chosen settings.

## 7. Coins, Treasury, and taxes

Coins are a separate seventh resource with an independent Treasury balance and no gameplay storage cap. They do not consume Castle or Storehouse capacity. A fresh game starts with zero Coins. Collection begins when a Treasury is complete, with no back tax from the time before its construction.

| Completed building | Base tax per minute at building Level `L` |
|---|---|
| House | `2 + floor((L − 1) / 3)` Coins |
| Tavern | `4 + floor((L − 1) / 3)` Coins |

`Coins per minute = combined building tax × (1 + 0.10 × (Castle Level − 1)) × tax rate multiplier`

The Castle increases collection by 10 percentage points at each finished upgrade, from 100% at Level 1 to 180% at Level 9. Show the expected Coins per minute and projected public order before the player changes the tax rate.

| Tax rate | Coin multiplier | Public order penalty |
|---|---:|---:|
| Low | 0.5× | 0 |
| Standard (default) | 1.0× | 10 |
| High | 1.5× | 25 |
| Severe | 2.0× | 45 |

Three Level 1 Houses and a Level 1 Tavern generate 10 base Coins per minute. At Castle Level 5, Standard tax pays 14 Coins per minute and High tax pays 21. Buildings under initial construction contribute no tax. A House, Tavern, Castle, or Treasury under upgrade retains its last completed effects until the upgrade finishes.

Collect automatically in minute batches and preserve fractional earnings for later ticks. Changing the rate affects future elapsed time. Offline collection uses the same rates and completion timestamps as online play, and can aggregate unchanged time intervals into one settlement calculation.

### Marketplace Coin spending

Once Marketplace and Treasury are both complete, offer material bundles. Each purchase debits Coins and credits the entire bundle if there is room in shared material storage.

| Bundle | Base price |
|---|---:|
| 20 Wood or 20 Stone | 10 Coins |
| 20 Wheat or 20 Iron Ore | 12 Coins |
| 10 Food or 10 Iron | 15 Coins |

Marketplace upgrades reduce the bundle price by 3% of the base cost per level above Level 1, rounded up to whole Coins with a minimum price of 1. Purchases are one-way for this pass. Early construction, quests, and Castle upgrades are reachable using only materials.

## 8. Population and public order

Each completed House contributes `8 + 4 × (House Level − 1)` population. Houses use their last completed level while upgrading. Public order is recomputed when population, ornaments, effective Player Level, or the active tax rate changes.

```text
Level bonus = min(40, 2 × (Player Level − 1))
Ornament bonus = min(45, sum of completed ornament points)
Population strain = ceil(total population / 12)
Public order = clamp(72 + level bonus + ornament bonus − population strain − tax penalty, 0, 100)
```

| Ornament | Public order points |
|---|---:|
| Garden | 3 |
| Statue | 4 |
| Fountain | 5 |
| Flag ornament | 1 |

| Public order | State | Material production speed |
|---|---|---:|
| 80–100 | Prosperous | 110% |
| 50–79 | Stable | 100% |
| 25–49 | Restless | 90% |
| 0–24 | Unrest | 75% |

Before the Treasury is operational, the tax penalty is zero. A larger population puts pressure on public order, and ornaments and Player Level help recover it. Speed modifiers change the elapsed time required for production and processing cycles. Batch amounts, resource capacity, and construction times use their own rules. The HUD shows the score, its major contributors, and the resulting production speed. The player can lower tax or add ornaments to recover from unrest.

## 9. Offline state, migration, and acceptance

- Extend the local save with cumulative XP, quest progress and claimed rewards, the Coin ledger and fractional accrual, and the tax rate. Population and public order derive from saved levels, buildings, ornaments, and tax settings.
- Preserve existing material stocks, placements, defense jobs, unlocked land, Moat, processor limits, and active timers. On migration, seed XP at the prior Player Level threshold. XP above the current Castle ceiling is banked. Existing completed tutorial objectives can be credited once, with Level 3 or higher legacy players entering the regular quest journal.
- Keep interval accounting deterministic. Advance through timestamps for construction completions, work batches, tax ticks, and quest milestones. Apply new rates from their change timestamp, and batch long periods where inputs are unchanged. Clock rollback grants no time or rewards. Tax and quest rewards are applied once, including after a reload.
- Verify a fresh kingdom can reach Player Level 3 with the tutorial, Level 4 using only Castle Level 1 content, and Level 25 with Castle Level 5. Verify the first Storehouse fits and unlocks, duplicate claims do not award XP, banked XP survives reloads, and old pending timers retain their original completion.
- Verify material storage caps and processor limits online and offline. Verify the Treasury has no gameplay Coin cap, higher Castle levels yield more tax, changing rates affects future accrual, and Houses and ornaments change public order in the intended directions. Verify Marketplace purchases cannot overfill storage or create Coins.

