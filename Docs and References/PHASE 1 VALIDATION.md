# Kingdoms Unbound · Phase 1 validation

## Windows build and repeatable checks

Open the project in Unity 6000.6.9f1 with Windows Build Support and Unity Pipeline installed. From the project folder in PowerShell, run:

```powershell
& './Tools/Test-Phase1.ps1'
& './Tools/Test-Phase1.ps1' -BuildWindows
```

The second command builds `Builds/Phase 1/KingdomsUnbound.exe` after the tests pass. Keep the executable beside its data folder and the rest of the generated build files. The shipped scene order is Start Menu, Starter Kingdom, and World Map.

The Windows x64 build on 5 December 2026 completed with zero errors and zero warnings. The standalone player opened a responsive window and its startup log contained no errors. The release test run passed all 48 Edit Mode and 3 Play Mode tests.

Rebind the supplemental prefabs and regenerate their hero renders with **Tools → Kingdoms Unbound → Bind Phase 1 Content**. The generated meshes, prefabs, palettes, and previews live in the project and go into the Player build.

## Automated checks

- The Edit Mode suite covers grid placement and moves, progression gates, tier transitions, perimeter and Moat rules, materials, Coins, construction limits, and save recovery. The Castle 1, 3, 6, and 9 cases compare a simulated online hour with an offline hour and check stock, output, and building identity after 30 offline days.
- The Play Mode suite exercises the first tutorial and a rotated placement, checks the upgrade preview against the actual Tier 2 mesh transition, and samples 96 extreme camera configurations. It uses isolated kingdoms and temporary saves.
- The visual review used the irregular perimeter with a Moat and checked the three finished Wall, Tower, and Gate tiers. The new research buildings and ornaments have model-based hero previews.

## Performance baseline

To rerun the profile, enter Play Mode at the Start Menu, then invoke:

```powershell
unity command script eval --file Tools/Phase1Performance.cs --timeout 65
```

The profile creates three isolated kingdoms and measures rendered frame times and simulation CPU time separately. Stop Play Mode once it returns. These are local Editor samples at 1920 × 840 on the development machine.

| Layout | Territory bounds | Entities | Median frame | 95th-percentile frame | Peak draw calls | 300 simulated seconds |
|---|---:|---:|---:|---:|---:|---:|
| Starter | 26 × 24 | 66 | 2.72 ms | 3.22 ms | 574 | 3.48 ms |
| Mid-size | 42 × 40 | 136 | 2.92 ms | 3.30 ms | 1,311 | 7.23 ms |
| Valley stress | 96 × 96 | 366 | 3.08 ms | 3.95 ms | 3,527 | 16.69 ms |

The valley layout measures the revised mountain boundary with an irregular 96 × 96 bounding box. Peak draw calls grow substantially with the perimeter and placed props. Performance validation on additional target PCs remains open.

## First-time player review

The automated first-run route covers the Journal, Build catalog, grid placement, and rotation. A fresh-player human session should record time to the first two producers, first processing output, first expansion, first Castle upgrade, and first Storehouse. Capture where the player needs help with placement, resources, the upgrade preview, or the offline return. Human feedback remains open.
