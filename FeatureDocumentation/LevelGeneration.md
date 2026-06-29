# Level Generation

## Purpose

Builds combat arenas and wave payloads at runtime for the **linear run** (`Combat×3 → Upgrade → repeat`). `EncounterBuilder` composes a `LevelBlueprint` from a queued `CombatEncounter`; `LevelLoader` instantiates the arena, spawns waves from `WaveSpec` + `EnemyCatalog`, and gates level exit behind an exit portal.

---

## Key Scripts

| Script | Path |
|---|---|
| `EncounterBuilder` | `Assets/Scripts/LevelGeneration/EncounterBuilder.cs` |
| `WaveComposer` | `Assets/Scripts/LevelGeneration/WaveComposer.cs` |
| `EncounterThemeRoller` | `Assets/Scripts/LevelGeneration/EncounterThemeRoller.cs` |
| `LevelBlueprint` | `Assets/Scripts/LevelGeneration/LevelBlueprint.cs` |
| `LevelLoader` | `Assets/Scripts/LevelGeneration/LevelLoader.cs` |
| `EnemyCatalog` | `Assets/Scripts/LevelGeneration/EnemyCatalog.cs` |
| `ArenaLayoutGenerator` | `Assets/Scripts/LevelGeneration/Xinshen/ArenaLayoutGenerator.cs` |
| `ArenaGraphGenerator` | `Assets/Scripts/LevelGeneration/Xinshen/ArenaGraphGenerator.cs` |
| `ArenaTilemapBuilder` | `Assets/Scripts/LevelGeneration/Xinshen/ArenaTilemapBuilder.cs` |
| `ArenaChunkPopulator` | `Assets/Scripts/LevelGeneration/Xinshen/ArenaChunkPopulator.cs` |
| `ArenaComposer` | `Assets/Scripts/LevelGeneration/ArenaComposer.cs` |
| `LevelExitPortal` | `Assets/Scripts/LevelGeneration/LevelExitPortal.cs` |

See also [Map / Run System](MapRunSystem.md) for progression and scene flow.

---

## Data Model

```
CombatEncounter (queued on run)
  ├─ EncounterTheme + EncounterThemePreview
  └─ EncounterSeed, CycleIndex

LevelBlueprint (runtime)
  ├─ GeneratedRoom or ArenaLayoutTemplate.Layout
  ├─ List<WaveSpec>
  ├─ EnemyCatalog
  ├─ float HpScale
  └─ IsUpgradeLevel (shop hub — no waves)
```

`WaveSpec` holds `List<EnemySpawnSpec>` (element + archetype + count + elite flag). Waves are composed at node entry from theme, cycle depth, and `PlayerLoadoutSnapshot`.

---

## Generation Flow

1. `LinearRunGenerator` queues combats with rolled themes (see MapRunSystem).
2. `NodeStarter` calls `EncounterBuilder.Build(encounter, settings, catalog, fallbackLayout)`.
3. `WaveComposer.Compose` builds 2–3 waves with element budgets and HP scaling.
4. `ArenaLayoutGenerator` carves a 16×16 room via `ArenaGraphGenerator` + `ArenaTilemapBuilder`, or uses a fallback prefab; `ArenaChunkPopulator` scatters props from `ObstacleCatalog`.
5. `LevelLoader.LoadLevel` spawns the player, runs waves, then spawns `LevelExitPortal` at `ExitSpawnPoint`.
6. Portal exit → `OnLevelClear` → map interstitial → next step.

**Two-phase clear:** `OnWavesComplete` (Stage Complete overlay) → portal spawn → `OnLevelClear` (advance run).

---

## Adding Content

- **Enemy prefabs:** maintain `EnemyCatalog` asset (`SwordGear → Create Enemy Catalog` menu).
- **Arena shells:** `ArenaLayoutTemplate` prefabs with `EnemySpawnPoint` markers; optional `ObstacleCatalog` for pillars/crates.
- **Shop hub:** `Shop_Arena` layout via `EncounterBuilder.BuildShopLevel`.

Legacy `EnemyWaveConfig` assets remain as reference but are no longer used by the run pipeline.
