# Map / Run System

## Purpose

**Linear infinite run:** `Combat ×3 → Upgrade → repeat`. No branching path choice — the map scene is an animated interstitial rail. Difficulty scales by `cycle_count` (not map columns). Shop and augment are merged into a single **Upgrade** hub on `Shop_Arena`.

---

## Key Scripts

| Script | Path | Role |
|---|---|---|
| `RunStepType` | `Assets/Aaron/Scripts/Map/RunStepType.cs` | Combat or Upgrade |
| `RunStep` | `Assets/Aaron/Scripts/Map/RunStep.cs` | One step on the queue |
| `LinearRunState` | `Assets/Aaron/Scripts/Map/LinearRunState.cs` | Queue + cycle/combat counters |
| `LinearRunGenerator` | `Assets/Aaron/Scripts/Map/LinearRunGenerator.cs` | Generates 3 combats + Upgrade blocks |
| `RunManager` | `Assets/Aaron/Scripts/Map/RunManager.cs` | Persistent singleton; owns run + scene routing |
| `LinearMapController` | `Assets/Aaron/Scripts/Map/LinearMapController.cs` | Scrolling map rail + token animation |
| `NodeStarter` | `Assets/Aaron/Scripts/Map/NodeStarter.cs` | Arena entry — builds blueprint, loads level |
| `UpgradeFlowController` | `Assets/Aaron/Scripts/Map/UpgradeFlowController.cs` | Upgrade hub: augment → roam → continue pad |
| `UpgradeHubBootstrap` | `Assets/Aaron/Scripts/Map/UpgradeHubBootstrap.cs` | Runtime wiring when prefab not hand-built |
| `UpgradeZoneTrigger` | `Assets/Aaron/Scripts/Map/UpgradeZoneTrigger.cs` | Walk zones → right-panel UI |
| `LevelPreviewPanel` | `Assets/Aaron/Scripts/Map/LevelPreviewPanel.cs` | Next 3 combat previews (minimap + element) |

---

## Flow

```
BootUp → TitleScene → (Play) → Map (interstitial)
  → token animates forward
  → Arena (combat or upgrade hub)
Combat: waves → Stage Complete (auto-fade) + exit portal → Map → next step
Upgrade: immediate augment → roam (shop/stats/gear/previews) → continue pad → Map
Defeat: input lock + defeat overlay (~3s, skippable) → TitleScene (run cleared; next Play starts fresh)
```

- `RunManager.HandleCombatPortalExited()` / `HandleUpgradeComplete()` request the Map scene.
- `LinearMapController` scrolls the rail and animates the player token, then calls `RunManager.OnMapInterstitialComplete()` which advances the step and loads the next scene.
- During Upgrade, `LinearRunGenerator.GeneratePreviewBlock` fills `LinearRunState.PreviewBlock` for the level preview UI.
- After the player leaves Upgrade, `RunManager` promotes `PreviewBlock` into the next playable queue via `LinearRunGenerator.BlockFromEncounters` (same encounters the player previewed).

---

## Run-long State

`RunManager` on `CoreSystems.prefab` persists across Map ⇄ Arena swaps:

- HP persists across combats (`PlayerGameplayManager.InitializeHealthForNewRun` only at run start).
- `ComboSystem` / `UltimateChargeTracker` reset at run start.
- `PlayerGameplayManager.DespawnPawn()` on Map; respawn at `PlayerSpawnMarker` on combat entry.

---

## Event Channels (`Assets/Aaron/ScriptableObjects/EventChannels/MapRun/`)

| Asset | Type | Use |
|---|---|---|
| `CombatHudVisibilityChannel` | Bool | Show/hide the combat HUD (hidden on Map) |
| `StageCompleteVisibilityChannel` | Bool | Show/hide the Stage Complete overlay |
| `StageCompletePerformanceChannel` | ComboPerformance | Carries the per-node performance summary |
| `DefeatOverlayVisibilityChannel` | Bool | Show/hide the defeat overlay |
| `DefeatContinueChannel` | Trigger | Defeat overlay finished / skipped → return to Title |

---

## Tests

EditMode tests in `Assets/Tests/`:

- `EncounterThemeTest` — theme roller + linear block shape
- `LinearRunPreviewTest` — preview → playable block promotion
- `RunQueuePromotionTest` — global combat index continuity
- `ElementalInteractionsTest` — RPS matrix
- `WaveComposerTest` — wave composition + augment mitigation

---

## Editor Wiring

On `RunManager` (CoreSystems prefab):

- `enemyCatalog` — **SwordGear → Create Enemy Catalog**
- `fallbackCombatLayout` (`Square_Arena`), `shopLayout` (`Shop_Arena`)
- Scene references: Map, Arena, RunEnd
- `sceneChangeRequestChannel`, `playerDefeatedChannel`

On `LevelLoader` (CoreSystems): `exitPortalPrefab` → `Assets/Visuals/Prefabs/Arena/ExitPortal.prefab`

On `Map.unity`: `LinearMapController` with `LinearCombatNode` / `LinearUpgradeNode` prefabs.

On `ShopLevel.prefab`: `UpgradeHubBootstrap` with augment channel + gold shop UI prefab.

Run **`SwordGear → Setup → Run All Level Gen Scene Setup`** after pulling changes.
