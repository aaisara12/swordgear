# SwordGear — Balancing & Tuning Reference

A one-stop catalog of every gameplay/feel knob for a final balancing session. Grouped by system, with where each value lives and what it does.

## How to read this

- **Code default vs LIVE.** Most gameplay values are `[SerializeField]` (**SF**) — the number in the `.cs` file is only the *reset default*; the value the game actually uses is authored on a **prefab** or **ScriptableObject** and can differ a lot. Rows marked **LIVE** were read from the serialized `.asset`/`.prefab`. **Always confirm LIVE numbers in the Unity Inspector before shipping** — YAML reads are high-confidence but not a substitute for the editor.
- **const/hardcoded** values only change by editing source (no Inspector override).
- ⚠️ marks a known inconsistency worth resolving (collected in [§18](#18-inconsistencies--cleanups-to-resolve)).

## Where the authored values live (asset map)

| System | Authored in |
|---|---|
| Per-enemy HP/speed/attack stats | Each prefab in `Assets/Visuals/Prefabs/Enemies/*.prefab` |
| Archetype roster, threat costs, element knobs | `Assets/Aaron/ScriptableObjects/EnemyCatalog.asset` |
| Elite multipliers | `Assets/Aaron/ScriptableObjects/ElitePresentation.asset` |
| Wave budgets / weights / difficulty ramp | `Assets/Aaron/ScriptableObjects/WaveComposerSettings.asset` |
| Combo system + Ultimate charge | `Assets/Aaron/Prefabs/CoreSystems.prefab` |
| Ultimate requirement | `Assets/Visuals/FX/UltSlashes/ElementalSlashAbility.asset` |
| Augment tier roll weights | `Assets/Aaron/ScriptableObjects/AugmentTierRollSettings.asset` |
| Shop item prices | each `LoadableStoreItem` `.asset` |
| Player stats, weapons, iframes, sword | the Player prefab + weapon prefabs |
| Camera feel (ortho size, damping, shake amplitude/freq, noise) | **Cinemachine components in-scene/prefab — not in any script; inspect in editor** |

---

## 1. Player — movement, dash, defense
`Assets/Scripts/PlayerController.cs` (all SF on the Player pawn prefab)

| Knob | Line | Default | Effect |
|---|---|---|---|
| `speed` | 34 | 3 | Base move speed (× `MoveSpeedMultiplier`) |
| `dashSpeed` | 28 | 10 | Dash velocity |
| `dashDuration` | 29 | 0.2 | Dash length (seconds); also the i-frame/phase window |
| `dashCooldown` | 30 | 1 | Time between dashes |
| `iFrameDuration` | 19 | 1 | Invulnerability after taking a hit |
| `iFrameBlinkInterval` | 20 | 0.1 | Sprite blink cadence during i-frames |
| `swordCatchRadius` | 18 | 1 | Auto-catch distance for the returning sword |
| `swordThrowCooldown` | 25 | 0.5 | Cooldown after a throw |
| `projectileSpeed` | 17 | 5 | Thrown-sword launch speed (× `ProjectileSpeedMultiplier`) |
| `recallTime` | 219 | 1 | Channel time before the sword flies back on recall |
| `recallSpeed` | 220 | 16 | Recall flight speed (× `ProjectileSpeedMultiplier`) |
| `recallMaxDuration` | 221 | 3 | Safety cap on recall flight before force-catch |

**Health** — `Assets/Aaron/Scripts/PlayerGameplayManager.cs`

| Knob | Line | Default | Effect |
|---|---|---|---|
| `baseMaxHp` | 48 | 100 (SF) | Player max HP (× `MaxHpMultiplier`). **HP persists across nodes**; refills only at run start / Rest node. |
| Regen tick | 211 | 1 s (const) | Regen applies `RegenPercentPerSecond`% of max HP each second (0 unless augmented). Ticks in realtime (works during augment pause). |

**Thrown sword physics** — `Assets/Scripts/SwordProjectile.cs`

| Knob | Line | Default | Effect |
|---|---|---|---|
| `maxSpeed` | 44 | 10 (SF) | Speed the blade decelerates toward in flight |
| `decelerationRate` | 45 | 2 (SF) | How fast it sheds excess speed down to `maxSpeed` |
| `spinSpeed` | 52 | 50 (SF) | Fire-blade visual spin |
| `wallEmbedDepth` | 60 | 0.28 (SF) | How far the blade sinks into a wall on lodge (feel) |

---

## 2. Player stat modifiers (augments)
`Assets/Aaron/Scripts/PlayerStatModifiers.cs` — set by stat-boost augments; each is a percent bonus that stacks **additively** onto a 1.0 base (50% + 50% = 2.0×).

| Stat | Default | Notes |
|---|---|---|
| `MoveSpeedMultiplier` | 1.0 | multiplies `PlayerController.speed` |
| `DamageMultiplier` | 1.0 | multiplies `GameManager.baseDamage` |
| `MaxHpMultiplier` | 1.0 | multiplies `baseMaxHp`; a max-HP increase also heals the gained amount |
| `RangedDamageMultiplierBonus` | 0.0 | **added** to `rangedMultiplier` (1.2) |
| `ProjectileSpeedMultiplier` | 1.0 | throw + recall speed |
| `UltimateChargeMultiplier` | 1.0 | ult charge gained per combo hit |
| `LifestealPercent` | 0.0 | % of damage dealt returned as HP |
| `RegenPercentPerSecond` | 0.0 | % max HP/sec |
| `MeleeRangeMultiplier` | 1.0 | scales melee reach, hitbox, seek radius (`MeleeAugmentUtility`) |
| `AttackSpeedMultiplier` | 1.0 | scales swing duration + cooldown (floored at 0.05) |

Instant-heal items also exist (heal % of max HP, consumed on pickup).

---

## 3. Damage & the elemental matrix
`Assets/Scripts/GameManager.cs`

| Knob | Line | Default | Effect |
|---|---|---|---|
| `baseDamage` | 24 | 10 | Base hit damage (before element matrix + `DamageMultiplier`) |
| `rangedMultiplier` | 26 | 1.2 | Thrown-sword damage multiplier (+ `RangedDamageMultiplierBonus`) |
| Effect tick loop | 208 | 1 s (const) | All status effects (burn/chill/static) tick once per second; durations are counted in ticks |

**Elemental interaction matrix** — `Assets/ElementalInteractions.cs` (`matrix[attacker][defender]` = damage ×).
Design: each element does **2×** to Physical and **0.5×** to itself; counter-cycle **Fire→Ice→Lightning→Wind→Fire** (each 2× the next, 0.5× the reverse); Physical is **weak (0.5×) into every element** ⚠️.

| Atk ↓ / Def → | Physical | Fire | Ice | Lightning | Wind |
|---|---|---|---|---|---|
| **Physical** | 1.0 | 0.5 | 0.5 | 0.5 | 0.5 |
| **Fire** | 2.0 | 0.5 | 2.0 | 1.0 | 0.5 |
| **Ice** | 2.0 | 0.5 | 0.5 | 2.0 | 1.0 |
| **Lightning** | 2.0 | 1.0 | 0.5 | 0.5 | 2.0 |
| **Wind** | 2.0 | 2.0 | 1.0 | 0.5 | 0.5 |

**Status effects** (`Assets/Scripts/Enemy/Enemy Effects/`)

| Effect | Knob | File:line | Default | Effect |
|---|---|---|---|---|
| Burn | `damage` | EnemyBurn.cs:6 | 1 | Damage per 1 s tick (does **not** feed combo/ult). Fire applies for 3 ticks. |
| Chill | `speedMultiplier` | EnemyChill.cs:6 | 0.5 | Enemy move-speed ×0.5 while chilled. Ice melee applies for `chillDuration` (5). |
| Static | `speedMultiplier` | EnemyStatic.cs:6 | 0.9 | Enemy move-speed ×0.9; chain-lightning re-hit deals bonus damage to already-static targets. |

---

## 4. Weapons (per element)
Shared melee defaults across weapons: `swingDuration 0.5`, `distanceFromPlayer 0.5`, `meleeCooldown 0.3`, `attackRadius 5` (auto-target seek), `dashFactor 0.2` (lunge fraction of gap to target), cleave `radius 2.5` / `duration 0.4`. All SF on the weapon prefabs.

**Physical** — `PhysicalWeapon.cs`: baseline swing, no charge. Melee hit = `baseDamage`; ranged hit = `baseDamage × rangedMultiplier`.

**Fire** — `FireWeapon.cs`

| Knob | Line | Default | Effect |
|---|---|---|---|
| `maxChargeTime` | 12 | 1 | Time to reach max charge (needs `Fire_ChargeMelee`) |
| charge damage bonus | 253 | ×(1 + 0.2·tier) | Damage scales per charge tier |
| max-charge burn | 257 | 3 ticks | Top-tier melee applies Burn |
| `cleaveRadius` / `cleaveDuration` / `cleaveBurnDuration` | 20–22 | 2.5 / 0.4 / 3 | Cleave AoE + burn |
| Bomb cascade `waves` / `bombsPerWave` | 126–127 | 3 / 5 | Max-charge eruption pattern |
| `fanAngle` / `startDistance` / `waveDistanceStep` / `waveDelay` | 128–131 | 60 / 1.5 / 1.2 / 0.15 | Cascade shape + timing |
| Ranged burn | 273 | 3 ticks | Thrown-sword hit applies Burn (needs `Fire_RangedBurn`) |

**Ice** — `IceWeapon.cs`

| Knob | Line | Default | Effect |
|---|---|---|---|
| `strongHitScaling` | 16 | 1.2 | 2nd-combo-hit hitbox/effect scale |
| `strongHitBonusDmg` | 27 | 10 | Bonus damage on the empowered hit (× combo) |
| `chillDuration` | 28 | 5 | Chill ticks applied by melee/cleave |
| `fieldSpawnInterval` | 21 | 0.2 | How often a thrown Ice sword drops a chill field (needs `Ice_RangedChill`) |
| `fieldDuration` | 22 | 3 | Chill-field linger |
| Chill-field tick | IceChillField.cs:8 | 0.2 | Re-applies Chill(1 tick) to enemies inside every 0.2 s |

**Lightning** — `LightningWeapon.cs`

| Knob | Line | Default | Effect |
|---|---|---|---|
| `thrustDistance` | 21 | 1.5 | Lunge distance on the 3rd-combo thrust (needs `Lightning_DashStrike`) |
| Chain: `searchRadius` | ChainLightningProjectile.cs:10 | 10 | Chain jump search radius |
| Chain: `searchConeAngle` | 11 | 60 | Forward cone for next jump |
| Chain: `travelSpeed` | 15 | 20 | Bolt travel speed |
| Chain: `staticDuration` | 16 | 3 | Static ticks applied per jump |
| Chain re-hit damage | 90 | 5 | Bonus damage to already-static targets |
| Chain visuals | 19–22 | points 10 / jagged 0.2 / flash 0.05 / fade 0.5 | Arc look |

**Element augments** (`UpgradeType`, `ElementManager.cs:8`): `Ice_EmpowerMelee`, `Ice_RangedChill`, `Fire_ChargeMelee`, `Fire_RangedBurn`, `Lightning_DashStrike`, `Lightning_ApplyStatic`, `Nonelemental_DemoUpgrade`.

**Imbue pickups** ⚠️ *(verify still on the live rail)* — `Embue.cs` + `FireEmbue/IceEmbue/LightningEmbue/WindEmbue.cs`: `effectDuration 10`, per-embue `damageMultiplier`, FireEmbue `burnDuration 3` / `burnDPS 5`.

> **Dead melee path** ⚠️: `BasicMelee.cs`, `FireMelee.cs`, `LightningMelee.cs` (the `IMeleeWeapon` classes) are instantiated but never struck — the live path is the `IElementalWeapon` weapons above. Ignore their values.

---

## 5. Enemies — base stats & feel
`Assets/Scripts/Enemy/EnemyController.cs`

| Knob | Line | Value | Effect |
|---|---|---|---|
| `hp` | 17 | **20 (LIVE prefab)** ⚠️ code default 100 | Enemy health (before spawn multipliers). **Tune on the prefab.** |
| `speed` | 16 | 2 (SF) | Base move speed |
| `FlashDuration` | 30 | 0.06 (const) | White hit-flash |
| `HitStopHitSeconds` / `HitStopKillSeconds` | 31–32 | 0.03 / 0.06 (const) | Freeze on hit / kill |
| `KnockbackBase` / `PerDamage` / `Max` / `Duration` | 33–36 | 2.8 / 0.105 / 6.3 / 0.12 (const) | Hit knockback impulse + suppression window |
| Hit shake: `ShakeDamageMin`→`Max` / `ShakeHitForceMin`→`Max` | 40–43 | 5→30 dmg maps to 0.15→0.45 force (const) | Camera kick scales with hit size |
| Kill shake: `ShakeKillForce` / `HpDivisor` / `BonusMax` | 44–46 | 0.7 + hp/60 up to +0.8 (const) | Tankier kills kick harder |
| `TelegraphPulseHz` | 59 | 2.5 (const) | Red wind-up warning pulse for charging attackers |

**Attack strategies** (SF, LIVE = value on the role's Physical prefab)

| Role | freq | range | proj spd | damage | charge | other |
|---|---|---|---|---|---|---|
| **Melee** (`MeleeAttackStrategy`) | 1 /s | contact | — | 10 | — | damages on collision |
| **Ranged** (`RangedAttackStrategy`) | **0.25** /s | 7 | 10 | 10 | 1.0 s | — |
| **Shotgun** (`ShotgunAttackStrategy`) | 0.35 /s | 6 | 9 | 4 ×5 pellets | 0.65 s | spread 40° |
| **Turret** (`TurretAttackStrategy`) | 3 /s intra-burst | 11 ⚠️ *(unused — fires at any range)* | 11 | 4 | 0.5 s | burst 6, reload 2 s |
| **Beam Sniper** (`BeamSniperAttackStrategy`) | 0.3 /s | 12 | — | 14 | 1.35 s | beam below |

**Beam** (`EnemyBeamLaser.cs`): `beamLength 16.5`, `beamWidth 0.38`, `beamActiveDuration 0.9`; damages the player **at most once per activation** ⚠️. Telegraph time = the sniper's `chargeUpTime` (1.35).
**Enemy projectile** (`EnemyProjectile.cs`): `lifetime 5`. Speed is set by the firing strategy, not here.

**Movement — Strafe** (`StrafeMovementStrategy.cs`, per-prefab): `strafeDistance` Melee 10 / Ranged 5 / Beam 7 / Shotgun 4.5; `strafeSpeed` 2 / 3 / 1.2 / 2.5; `tolerance 1`; direction flips every 1–3 s. Turrets use `Stationary` (no movement).

---

## 6. Enemy element & elite modifiers
Live stat = base prefab value × DifficultyCurve × ElementKnobs × Elite (all multiplicative, applied at spawn).

**Element knobs** — `EnemyCatalog.asset` `elementKnobs`, fallback `ElementStatKnobs.DefaultFor`. Applied **only** when the archetype has `applyElementKnobsAtSpawn = true` (BeamSniper / Shotgun / Turret / all Wind). **Melee & Ranged bake element stats into the prefab instead** ⚠️.

| Element | hp | dmg | speed | atkRate | chargeTime | projSpd |
|---|---|---|---|---|---|---|
| Physical | 1 | 1 | 1 | 1 | 1 | 1 |
| Fire | 1 | 1.4 | 1.5 | 1.15 | 1 | 1.5 |
| Ice | 2.25 | 2 | 0.5 | 0.85 | 1.1 | **0.5 (asset)** ⚠️ code says 1.0 |
| Lightning | 1 | 0.5 | 2.75 | 2 | 0.25 | 2 |
| Wind | 0.6 | 1 | 2.2 | 1.25 | 0.6 | 1.7 — **code-only** ⚠️ (not in the asset) |

**Elite** — `ElitePresentation.asset`: hp ×2, damage ×1.5, speed ×1.1, scale ×1.4.
**Spawn presentation** — `EnemySpawnPresentation.cs`: `spawnDurationFallback 0.75` — combat + collider disabled during spawn (effective spawn-invuln window).

**Threat costs** — `EnemyCatalog.asset` (spent by the wave composer):

| Role | Physical | Fire/Ice/Lightning | Wind |
|---|---|---|---|
| Melee | 10 | 15 | 11 |
| Ranged | 10 | 15 | 13 |
| Shotgun | 20 | 25 | 15 |
| Turret | 20 | 30 | 17 |
| Beam Sniper | 25 | 30 | 19 |

---

## 7. Waves, difficulty & run structure
**`WaveComposerSettings.asset`** (LIVE) — the main difficulty dial. A run is blocks of **3 combats + 1 upgrade**; each combat uses a profile by its slot (0/1/2) in the block.

Per-combat profiles (slot → threat budget / wave-count range / elite):

| Slot | threat budget | waves | guaranteeElite |
|---|---|---|---|
| Combat 0 | 80 | 2 | no |
| Combat 1 | 110 | 2–3 | no |
| Combat 2 | 140 | 3 | **yes** |

Block scaling (per block index): threat **+30%**, enemy HP **+25%**, enemy damage **+10%**.

Composition limits: `maxEnemiesPerWave` **12**, `minEnemiesPerWave` **4**, `delayAfterClear` 1.5 s, `themedElementBias` 0.80 (chance a spawn uses the theme element).
Hard clamps (code): waves per encounter 1–8; ≤64 spend iterations per wave.

Theme & role weights are per-slot arrays in the asset (`themeWeightsCombat0/1/2`, `roleWeightsCombat0/1/2`) — early waves are melee/physical-heavy, later waves shift toward ranged/elemental. Theme order = `Mixed, Physical, Fire, Ice, Lightning, Wind`; role order = `Melee, Ranged, BeamSniper, Shotgun, Turret`.

**Fallback curve** (`DifficultyCurve.cs`, used only if no composed settings): HP +0.25/block +0.15/combat; damage +0.10/block +0.05/combat.

⚠️ Per-profile `hpMultiplier`/`damageMultiplier` on CombatProfile are effectively **dead** — `ResolveProfile` recomputes HP/damage from block index and ignores them.

---

## 8. Combo & scoring
**`CoreSystems.prefab`** (LIVE) — `ComboSystem.cs`. Note LIVE augment thresholds are **far** higher than code defaults.

| Knob | Line | Code default | LIVE | Effect |
|---|---|---|---|---|
| `comboDuration` | 12 | 3 | 3 | Base combo timer (s) |
| `comboTimerExtension` | 13 | 3 | 3 | Timer added per *fresh* (non-repeated) move |
| `stalenessFalloff` | 14 | 1 | 1 | Diminishes extension for reused moves |
| `hitBasePoints` | 23 | 1 | 1 | Points per hit (× multiplier) |
| `killBonusPoints` | 24 | 3 | 4 | Points per kill (× multiplier) |
| `rapidStreakBonusPoints` | 25 | 5 | 2 | Bonus on a rapid streak |
| `rapidWindowSeconds` | 27 | 1 | 0.5 | Rapid-hit window |
| `rapidHitsRequired` | 28 | 3 | 3 | Hits in window → +1 multiplier + bonus |
| `maxMultiplier` | 31 | 5 | 5 | Multiplier cap |
| `mediumPointsThreshold` | 34 | 20 | **800** | Silver augment tier floor |
| `highPointsThreshold` | 35 | 50 | **1000** | Gold augment tier floor |
| `elitePointsThreshold` | 36 | 100 | **2000** | Diamond augment tier floor |

Mechanics: timer only extends when the move differs from the immediately previous one; multiplier +1 on rapid streak and on kill.

---

## 9. Ultimate
`CoreSystems.prefab` (`UltimateChargeTracker`) + `ElementalSlashAbility.asset`.

| Knob | Where | Value | Effect |
|---|---|---|---|
| `_ultAvailableTimerBonus` | UltimateChargeTracker.cs:16 | 2 | Combo-timer seconds granted when the ult becomes available |
| Charge per combo hit | :80 | 1.0 × `UltimateChargeMultiplier` | Charge accrued per matching-element combo hit |
| Charge decay | :100 | full reset on combo break | No gradual decay — charges wipe when the combo drops |
| Requirement (LIVE) | ElementalSlashAbility.asset | **Fire × 3** | 3 Fire-element combo hits to charge the ult |

---

## 10. Economy & augment tiers
`AugmentTierRollSettings.asset` roll weights: **Bronze 50 / Silver 20 / Gold 20 / Diamond 10**. A rolled tier is raised up to the combo-earned floor (see §8). Item prices are per-`LoadableStoreItem` `.asset` (`cost`). Starting currency: real run **0** (`GameInitializer`); dummy loader 1000 for testing.

---

## 11. Camera & screen shake
`Assets/Aaron/Scripts/CinemachineTrackingTargetFromGameManagerSetter.cs`: default `Shake()` force **1**; multiple hits in a frame collapse to the strongest single impulse; impulse direction is fixed `down`. Callers: player hurt (1), defeat (2.5), plus the damage-scaled enemy hit/kill shakes in §5.

> **Not in code:** camera orthographic size (zoom), follow/aim damping, and the impulse amplitude/frequency/noise profile live on the **CinemachineCamera + CinemachineImpulseSource** components — tune them in the Inspector (also the `Attack Control Region (Player Centric)` prefab).

---

## 12. UI feel

**CombatHUD.cs**: combo fade in 0.15 / out 0.4; combo-count pop ×1.4 for 0.15 s; ultimate key `Q`.
**WaveAnnouncer.cs**: fadeIn 0.28 / hold 1.1 / fadeOut 0.35; introYOffset 72; startScale 0.35; punch 1.14; incoming SFX `Sword_Stick`, cleared SFX `Bounce`.
**PlayerHealthBarUI.cs**: `lowHealthThreshold` 0.3; `damageChunkDelay` 0.35; `healLerpSpeed` 6; damage flash 0.12; bar shake 0.18 s @ strength 6; pop ×1.08.
**DamageUI.cs**: number lifetime 0.5; size ramps `minSize 0.5`→`maxSize 1.8` over `minDamage 5`→`maxDamage 30`; pop overshoot 0.3 for 0.12 s.
**StageCompleteStateController.cs**: `displayHoldSeconds` 4; `fadeDurationSeconds` 1.
**DefeatStateController.cs**: hold 3; fadeIn 0.4; BGM duck to 0.2 over 0.5; tap-to-skip grace 1 s.
**Minimap** (`MinimapController.cs`): `minimapPanelSize` 220 px; `visibleWorldSize` 40 (zoom — lower = closer); `MaxEnemyBlips` 16. Map texture `Resolution` 256 (`MinimapMapGenerator.cs`).
**Ultimate charge circle / radial timers**: cosmetic radii, spin 90°/s, pulse — see `UltimateChargeCircleUI.cs`, `RadialBorderTimer.cs`.
**Run map interstitial** (`LinearMapController.cs`): `interstitialHoldSeconds` 1.5; node spacing 270; token pulse 1.15 s.

---

## 13. Level flow & transitions

| Knob | File:line | Default | Effect |
|---|---|---|---|
| Wave delay fallback | LevelLoader.cs:133 | 1.5 | Between waves if no `DelayAfterClear` |
| Exit-portal offset | LevelLoader.cs:430 | +2.5 Y | Portal placement without an ExitSpawnPoint |
| Augment-shop load timeout | PostCombatAugmentFlow.cs:14 / UpgradeFlowController.cs:13 | 10 s | Spawns portal even if the shop never loads |
| Post-clear beat | PostCombatAugmentFlow.cs:17 | 0.75 | Pause before the augment pick |
| Scene transition delay | SceneTransitioner.cs:25 | 0.5 | Loading-screen show/hide padding |
| Room grid size | RoomDefinition.cs:33–34 | 16 × 16 | Authored room cells |

*(Portal trigger radius lives on the portal prefab's Collider2D, not in code.)*

---

## 14. Audio
`AudioSystem.cs`: `initialPoolSize` 5; `unusedLifetime` 10 s; default one-shot/loop volume & pitch 1; all sources 2D. Master default volume 1 (`MasterVolumeSettings.cs`). Per-clip volume/mixer group are authored in the `AudioLibrary` asset.

---

## 15. Input feel

| Knob | File:line | Default | Effect |
|---|---|---|---|
| `idleZoneRadiusPercent` | InputManager.cs:7 | 0.2 | Stick magnitude below which input is "idle" (move vs idle) |
| Hold safe zone / validate time | ButtonHoldWithSteadyJoystickInteraction | 0.2 / 0.3 s | Drift tolerance + hold time to register a hold |
| Tap safe zone / invalidate time | ButtonTapWithSteadyJoystickInteraction | 0.2 / 0.3 s | Tap drift + max window |
| Throw active zone min/max | ZoneReleaseInteraction | 0.2 / 1.0 | Inner/outer radius of the throw "release zone" |
| 2D hold start | HoldInteraction2d | 0.03 s | Charge-start delay |
| Joystick travel | JoystickVisualProvider.cs:11 | 300 px | Max knob travel |
| Aim-abandon | PlayerGameplayInputManager.cs:11 | 3 frames | Centered-stick frames before an aim session cancels |

---

## 16. Gear
`GearManager.cs`: `slotCount` 8; ring `radius` 2; `spinSpeed` 0 (auto-spin, pauses while sword in flight); starter tiles Wind/Lightning/Fire/Ice; starter inventory Fire, Fire, Ice. `GearController.rotationSpeed` 10. Gear editor pauses the game (`timeScale = 0`) while open.

---

## 17. Charge / imbue / recall VFX & tutorial feel (rarely balance-critical, listed for completeness)
- **Melee charge indicator** (`MeleeChargeWorldIndicator.cs`): VFX scale 1.35→1.95, emission 40→130, max-charge pulse 0.45 s.
- **Charge/imbue joystick indicators**: overlay alpha 0.72, glow 0.38, dash-mode scaling 0.5.
- **Auto-aim pointer** (`PlayerWeaponIndicator.cs`): `targetRadius` = 5, rescan every 0.15 s, rotate 720°/s.
- **Lodged-sword tether** (`SwordLodgedIndicator.cs`): `maxTetherRange` 4, recall escalation ×1.5, pulse 4 Hz.
- **Catch explosion** (`CatchExplosionFX.cs`): lifetime 0.7, ring 0.45 s.
- **Tutorial slow-mo** (`SwordProximityTimeDilation.cs`): `catchRadius` 3, `slowScale` 0.35, lerp 8.

---

## 18. Inconsistencies & cleanups to resolve
1. **Ice projectile speed**: `0.5` in `EnemyCatalog.asset` vs `1.0` in `ElementStatKnobs.DefaultFor`. Pick one.
2. **Wind element knobs** aren't in `EnemyCatalog.asset` — all Wind enemies silently use the hardcoded `DefaultFor(Wind)`. (Wind enemy prefabs are also new/untracked in git.)
3. **Melee & Ranged ignore element knobs** (`applyElementKnobsAtSpawn = false`) — their elemental variance is baked per-prefab; the knobs table doesn't apply to them.
4. **CombatProfile per-slot HP/damage are dead** — `ResolveProfile` recomputes from block index.
5. **Turret `attackRange` (11) is unused** — turrets fire regardless of distance.
6. **Physical is weak (0.5×) into every element** — confirm this is intended (Physical is the default/unimbued state).
7. **Enemy HP code default (100) ≠ prefab (20)** — always tune HP on the prefab.
8. **Legacy/verify**: `BasicMelee`/`FireMelee`/`LightningMelee` (dead), `EnemySpawner` (prototype scenes only), `Embue` pickups, deprecated `MapGenerationSettings` branching fields.

---

## 19. Suggested tuning order for the session
1. **Time-to-kill first.** `baseDamage 10` vs enemy `hp 20` = 2 base hits; an elemental 2× counter = 1 hit. Set the base TTK you want by tuning `baseDamage` + prefab `hp` together, *then* layer difficulty scaling.
2. **Difficulty ramp.** Per-combat budgets (80/110/140) and block scaling (+30% threat / +25% HP / +10% dmg per block) — check the curve over a full run, not one fight.
3. **Combo economy.** Confirm the LIVE augment thresholds (800/1000/2000) are actually reachable in a short booth run — they're 8–20× the code defaults; a demo player may never hit Silver.
4. **Readability windows.** Enemy charge times (Ranged 1.0 / Shotgun 0.65 / Beam 1.35 / Turret 0.5) vs projectile speeds — make sure telegraphs are dodgeable at the intended fight distances.
5. **Player survivability.** `baseMaxHp 100`, `iFrameDuration 1`, `dashCooldown 1` — the levers for how forgiving the demo feels.
6. **Element identity.** The matrix + per-element enemy knobs (fast/weak Lightning, tanky/slow Ice) define the rock-paper-scissors; verify each element has a clear best/worst matchup that reads in play.
