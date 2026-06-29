# SwordGear Project Index

> **For AI agents:** Read this file at the start of a session for project-wide orientation. For system design details, use the per-feature docs linked from [AGENTS.md](../AGENTS.md). Last indexed: 2026-06-24.

---

## Stack

| Item | Value |
|---|---|
| Unity | 6000.3.13f1 |
| Render pipeline | URP 17.3.0 (`Assets/Settings/UniversalRP.asset`) |
| Input | New Input System (`PlayerControls.inputactions`, `MainInputActions.inputactions`) |
| Cinemachine | 3.1.5 |
| Agent bridge | CoplayDev Unity MCP (see AGENTS.md) |
| Assembly | Single runtime asmdef: `Assets/Main.asmdef` (Aaron + Scripts together) |

---

## Runtime Scene Flow

```
BootUp → TitleScene → (Play) → Map interstitial → Arena (combat or upgrade)
  → portal/continue pad → Map → … Combat×3 → Upgrade → repeat
```

Linear infinite run: **Combat ×3 → Upgrade → repeat**. The Map scene is an animated rail (no branching). See [MapRunSystem.md](MapRunSystem.md).

### Primary scenes (`Assets/Scenes/Main/`)

| Scene | Role |
|---|---|
| **BootUp** | Build index 0. Spawns `CoreSystems.prefab`, runs `GameInitializer`, transitions to start scene |
| **TitleScene** | Menu; **Play** calls `RunManager.StartNewRun()` → `Map` |
| **Map** | Linear rail interstitial (`LinearMapController`); token animates forward each step |
| **Arena** | Combat or Upgrade hub: `NodeStarter` → `EncounterBuilder` → `LevelLoader` |
| **CombatHUD** | Additive HUD; Stage Complete overlay + `WaveAnnouncer` |
| **AugmentShop** | Additive augment picker (triggered on Upgrade enter) |

**BootUp config:** `startScene` = **TitleScene**. Defeat returns to Title; `RunManager` clears run state.

### Additive auxiliary scenes (loaded by `CoreSystems.prefab` via `AuxiliarySceneAdder`)

| Scene | Path |
|---|---|
| Loading overlay | `Assets/Aaron/Scenes/Loading.unity` |
| Joystick UI | `Assets/Aaron/Scenes/JoystickControls.unity` |
| Augment shop UI | `Assets/Aaron/Scenes/AugmentShop.unity` |
| Combat HUD | `Assets/Scenes/Main/CombatHUD.unity` |

Scene swapping: `SceneTransitioner` queues scene requests to avoid race conditions on rapid transitions.

### Dev / legacy scenes (not production flow)

- `Assets/Scenes/Prototype*.unity`, `Assets/Scenes/Test Scenes/*`
- `Assets/Aaron/Scenes/GoldShop*.unity`, `TitleSceneTest`, `PawnTest`, `PCControlsTest`

---

## Core Prefab: `CoreSystems.prefab`

Path: `Assets/Aaron/Prefabs/CoreSystems.prefab`

| Component | Script |
|---|---|
| GameInitializer | Boot + PlayerBlob init |
| SceneTransitioner | Scene swap + loading screen (queued requests) |
| PlayerGameplayManager | Pawn spawn/HP/regen |
| PlayerStatModifiers | Augment stat stacking |
| GameManager ⚠️ | Legacy damage/elements (matchup mitigation hooked here) |
| ElementManager | Active element + weapon routing |
| ComboSystem | Combo streak scoring |
| **RunManager** | Linear run queue, scene routing, preview block generation |
| **LevelLoader** | Wave spawn, two-phase clear, exit portal |
| UltimateChargeTracker | Ultimate charge (persists run-long) |
| InGameAugmentsManager | Augment offerings |
| AudioSystem | Pooled audio |

Legacy `RoundGenerator` removed.

---

## Level Generation Pipeline

See [LevelGeneration.md](LevelGeneration.md).

```
LinearRunGenerator → CombatEncounter queue
NodeStarter → EncounterBuilder → LevelBlueprint
  → ArenaLayoutGenerator (Xinshen graph + tilemap + props)
  → WaveComposer (runtime waves from theme + loadout)
LevelLoader → spawn → waves → portal → map
```

Data: `EnemyCatalog.asset`, `ObstacleCatalog.asset`, `Square_Arena.asset`, `Shop_Arena.asset`.

Editor setup: **`SwordGear → Setup → Run All Level Gen Scene Setup`**.

---

## Tests (`Assets/Tests/`)

| File | Coverage |
|---|---|
| `ElementalInteractionsTest` | RPS matrix |
| `EncounterThemeTest` | Theme roller + linear blocks |
| `WaveComposerTest` | Wave composition + augment tier |
| `LinearRunPreviewTest` | Preview block promotion |
| `RunQueuePromotionTest` | Global combat index continuity |
| `ArenaGraphGeneratorTest` | Procedural arena graph |
| Shop/serializer tests | `ItemStorefrontTest`, `PurchaseUtilityTest`, `UpgradeSerializerTest` |

**~40 EditMode tests** — run via Unity MCP `run_tests` or Test Runner.

---

## Key Paths

- Run system: `Assets/Aaron/Scripts/Map/`
- Level gen: `Assets/Scripts/LevelGeneration/` + `Xinshen/`
- Feature docs: `FeatureDocumentation/`
- Map rail prefabs: `Assets/Aaron/Prefabs/Map/LinearCombatNode.prefab`, `LinearUpgradeNode.prefab`
- Upgrade hub: `Assets/Visuals/Prefabs/ShopLevel.prefab` + `UpgradeHubBootstrap`
