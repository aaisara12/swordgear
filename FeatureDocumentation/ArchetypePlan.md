# Archetype Plan — finish every weapon, then two archetypes each

> **Goal:** Every core element's tap and charge match the team design doc, and every element gets two
> mutually exclusive **archetypes**, offered as augments: take one and its sibling is gone for the run.
> **Scope:** Fire, Ice, Lightning, Wind, Earth, Dark, Light. Not Physical. Source: the team's Google
> design doc, "Sword changes to match that element" block (local copy read for this plan).
> **Order:** Light first (smallest, proves the lock), then Earth → Fire → Dark → Ice → Wind → Lightning.
> Each element: its tap/charge fix, then its two archetypes.
>
> Approved 2026-11-01. The status table is kept current as commits land.

---

## Context

The OpenSauce feedback said upgrades "don't create distinct playstyles". The design doc answers with a
weapon per element plus two archetypes each. The Element Expansion work landed Earth, Dark and Light, but
the four original elements predate the doc: Ice and Wind have **no charge**, Fire's charge is locked
behind an augment and fires a bomb fan rather than meteors, and Earth's shot doesn't pierce. No
archetypes exist.

The user wants it lean: no per-archetype class tree, little boilerplate, reuse what exists.

## How archetypes work (the whole system)

The existing upgrade path already does nearly everything:

- **An archetype is just an `UpgradeType`.** Appended to the enum (`ElementManager.cs:8`), named
  `<Element>_<Name>`. Element tagging, the ultimate ledger, the run reset and the debug menu all work off
  that name with no changes. Weapons already receive `HashSet<UpgradeType>` in every hook and branch on
  `upgrades.Contains(...)`.
- **One small store-item class, `ArchetypeStoreItem : ElementUpgradeLoadableStoreItem`**
  (`Assets/Aaron/Scripts/ShopSystem/`). It has one serialized field, `sibling`, and overrides the
  existing virtual `IsOfferable` (honoured by `IItemCatalogExtensions.cs:64`), the same way
  `LearnTuneStoreItem` does:
  ```
  IsOfferable = element equipped && !owned(self) && !owned(sibling)
  ```
  `owned` = `ElementManager.Instance?.HasUpgrade(x) == true`, which is already synced from the inventory.
  The element comes from `UpgradeTypeSerializer.TryGetElement`.
- **`GearManager.IsElementEquipped(Element)`**, a static helper of about 8 lines that returns true when
  there's no Instance, matching LearnTune. All 7 elements are equipped today, so this only matters once
  loadouts vary.
- **Assets:** `Assets/Aaron/ScriptableObjects/Items/Archetypes/arch_<element>_<name>.asset`, **Diamond
  (Elite)** tier, `id` typed as `elem-upgrade-<Enum>`. The custom inspector skips subclasses, so assets
  are created and filled through MCP. The catalog is reloaded with "Load From Folder", which also makes
  them grantable from the debug menu.
- **Both enum values are appended in the element's first archetype commit**, so `sibling` can point at
  a real value. Each archetype's *asset* lands with its behaviour, so nothing inert is ever offered.
- **Both owned** (only possible through the debug menu): each weapon branches with a fixed priority, so
  nothing fires twice.
- **Weapon state lives in the weapon** (fan in flight, mirage count, Cadenza cursor, brute). It is reset
  in `OnBuffStart`/`OnBuffEnd` like Lightning's `empoweredUntil`. Ownership itself is derived from the
  inventory, so a new run resets it for free.

## Rules

1. **Playtest gate.** Every commit answers *"what can I do in Play Mode that I couldn't before?"*
2. **Clean compile.** After every C# change: `refresh_unity`, then `read_console` for errors; continue
   only at zero. EditMode suite after any shop or augment change.
3. **Verified in play through MCP** before a commit is marked done (grant through the blob or debug
   menu, drive `BeginChargeAttack`/`ReleaseChargeAttack`, screenshot).
4. **Regression check.** The other elements must still tap and charge as before.
5. **Visuals in prefabs and clips** (AGENTS.md), in the cartoon style: code only places, aims and
   Y-scales pooled prefabs. Fades, spins and falls are AnimationClips. New prefabs go under
   `Assets/Visuals/`, never `Prototype*/`.
6. **Numbers are starting knobs.** Every value below is a serialized field, tuned in playtest.
7. **Commit straight to `main`, never push.**

---

## Status

| Commit | Title | Committed | Editor pass | Verified in play |
|---|---|---|---|---|
| 00 | Add this plan to FeatureDocumentation | ✅ | n/a | n/a |
| 01 | Archetype lock + Light **Jackpot** (Grand Chord leaves the base kit) | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 02 | Light **Cadenza** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 03 | Earth: the shot pierces — **superseded**: pierce is Buster-only since 2026-11-15 | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 04 | Earth **Gatling** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 05 | Earth **Buster** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 06 | Fire: charge is base kit and calls meteors | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 07 | Fire **Beams** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 08 | Fire **Cluster bombs** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 09 | Dark: every Dark melee kill raises a shade | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 10 | Dark **Horde** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 11 | Dark **Abomination** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 12 | Ice: charge — spear rush | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 13 | Ice **Combo** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 14 | Ice **Zone** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 15 | Wind: charge — boomerang fan | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 16 | Wind **Enlarge** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 17 | Wind **Absorb** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 18 | Lightning: hit intercept + **Flow** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 19 | Lightning **Mirage** | ✅ | ✅ 2026-11-01 | ✅ MCP |
| 20 | Docs + final playtest list | ✅ | n/a | n/a |

Already matching the doc, so no change: Light's tap and charge, Dark's arc swing and blink-circle,
Lightning's tap and sheathe-iaido counter, Earth's rooted aim, Fire's tap (weak sweep + homing fireballs),
Ice's tap thrust, Wind's reflecting tap.

---

## L — Light

### Commit 01 — Archetype lock + Jackpot

| | |
|---|---|
| **Adds** | `ArchetypeStoreItem`; `GearManager.IsElementEquipped`; `UpgradeType.Light_Jackpot`, `Light_Cadenza`; `arch_light_jackpot.asset` (sibling Cadenza) |
| **Changes** | `LightWeapon.PlayRolledTune` passes `jackpot` to `HarpTune.Roll` only when `Light_Jackpot` is owned (null otherwise; `Roll`'s null branch is already tested). `jackpotChance` on CoreSystems goes from 0.03 to **0.20** (first shipped at 0.08; raised to 0.20 after the 2026-11-15 playtest) |
| **Fix** | Two mis-numbered existing assets: `up_elec_3` (Thunderstep) `elementUpgrade` 7→9 and `up_generic_attunement` 8→10. Today Thunderstep is tagged and counted as a Wind augment, and opening either asset in the Inspector silently rewrites it into a duplicate Wind upgrade |
| **Verify** | 300 Elite offer rolls: Jackpot appears; after granting it, 0 appearances. Base Light never rolls the jackpot over 2k rolls; with it the rate matches `jackpotChance`. EditMode suite passes |
| **Verified** | 300 Elite rolls: Jackpot offered 76 times, then 0 once owned. 250 real `OnTap`s: 0 Grand Chords without the archetype; the roll lands 8.04% over 20k with it (at the original 0.08). Thunderstep now tags `@Lightning`, Attunement rolls its element. EditMode 104/104 |
| **Playtest** | Fresh run: Light never plays the jackpot. Take Jackpot → "JACKPOT!" about 1 tap in 5 |

### Commit 02 — Cadenza

| | |
|---|---|
| **Adds** | `arch_light_cadenza.asset` (sibling Jackpot) |
| **Effect** | Tap plays the **next** tune in a fixed cycle over `repertoire.Owned` (starters, then learned tunes in `learnable` order), skipping the Jackpot family. Charge strums the **last played tune** `round(lerp(2,5,charge))` times instead of independent rolls. With nothing played yet, the charge plays the next tune first |
| **State** | `cadenzaIndex`, `lastTune` on `LightWeapon`, reset in `OnBuffStart`. Cadenza beats Jackpot if both are owned |
| **Verify** | Owning one archetype → the other never appears in 300 Elite rolls (the lock, end to end) |
| **Verified** | Before: Jackpot 75 / Cadenza 77 appearances in 300 Elite rolls; after taking Cadenza: 0 / 0. Taps played Flurry, Lullaby, Fortissimo, Flurry, Lullaby; a full hold then strummed five Lullabies. `HarpTune.NextInCycle` + a `HarpRollTest` case; EditMode 105/105 |
| **Playtest** | Taps cycle Flurry → Lullaby → Fortissimo → …; hold strums the last tune 2–5 times; Jackpot is gone from offers |

---

## E — Earth  *(quick press stays doing nothing — user decision)*

> **Since merge `3325504`** Earth's charge is Ming's 3-tier version with the turret visual (each tier
> 0.35s, fixed rock/blast steps) rather than the continuous ramp the numbers below were measured on. Gatling
> and Buster sit on top of it unchanged in behaviour; Gatling's release now plays the turret's fire.
>
> **Pierce is Buster-only (user decision 2026-11-15).** Base Earth keeps bursting on the first enemy it
> hits — the blast-into-a-group identity from the Element Expansion — and Buster becomes the rock that
> drives through the line. Done as a commit on top rather than rewriting 03–05; `EnablePierce` stays as
> commit 03 built it.

### Commit 03 — The shot pierces

| | |
|---|---|
| **Adds** | `PlayerProjectile.EnablePierce()` (opt-in like `EnableHoming`/`EnableExplosion`, reset in `OnSpawned`): each enemy takes the shot's **direct** damage once (its own hit set, separate from `blastHits`), and the rock keeps flying. It bursts on the Arena layer, **and on timeout** when piercing (today a timed-out shot vanishes) |
| **Changes** | `EarthWeapon.LaunchRock` enables pierce; the class comment ("all damage comes from the blast") is updated |
| **Accepted** | An enemy by the wall can take the pierce hit and the burst. The burst share is a knob if that's too strong |
| **Verified** | Three enemies staged 2.5 / 4.5 / 6.5 in front, a 0.8s-charged rock: each took exactly 16.8 (base 8 × 2.1), and the rock flew on to burst at the wall 35 away |
| **Playtest** | *(Superseded — base Earth no longer pierces; see Buster.)* A charged rock tears through a line of enemies and bursts on the wall behind them |

### Commit 04 — Gatling

| | |
|---|---|
| **Adds** | `UpgradeType.Earth_Gatling`, `Earth_Buster`; `arch_earth_gatling.asset` |
| **Changes** | `PlayerController.UpdateAimLock` also sets `transform.up = aim` while rooted (one line), so a weapon can read live aim mid-hold |
| **Effect** | After the 0.5s build, `Update` fires small rocks (0.35×, scale 0.45, no pierce or burst) on an interval easing from 0.30s to 0.08s over 2s of firing, scaled by `MeleeAugmentUtility.ScaleCooldown`. Release ends the volley without a big shot. Phase label "FIRING". Gatling beats Buster if both |
| **Verified** | A real 2.6s hold on one staged enemy: first hit at 0.60s (0.5s build + flight), 11 rocks of exactly 2.8 (base 8 × 0.35) before release, phase label "FIRING", root lifted on release. Screenshot shows the stream along the aim line |
| **Playtest** | Hold Earth → the turret builds, then spits rocks faster and faster wherever the left stick aims |

### Commit 05 — Buster

| | |
|---|---|
| **Adds** | `arch_earth_buster.asset` |
| **Effect** | Rock scale ×1.6, applied **after** the existing 1.6 cap (otherwise a full charge gains nothing). Enemies the rock's body passes through (the centre line) take ×2 direct damage. The burst is unchanged. **Since 2026-11-15 Buster is the only rock that pierces** — base Earth bursts on the first enemy |
| **Verified** | Gatling 52 / Buster 75 appearances in 300 Elite rolls, then 0 / 0 after taking Buster. The same 0.8s charge as commit 03: rock scale 1.328 (0.83 × 1.6) and each of three staged enemies took 33.6, double the plain rock's 16.8 |
| **Playtest** | A huge rock that drives through the whole line for double damage, then bursts where it stops — unlike the plain rock, which bursts on the first enemy |

---

## F — Fire

### Commit 06 — The charge is base kit and calls meteors

| | |
|---|---|
| **Changes** | Charge no longer needs `Fire_ChargeMelee` (`OnCharge` and `CanShowChargeIndicator` gates removed). `OnTap` gets an explicit `isCharging` release branch |
| **Effect** | Release calls **1 / 3 / 5 meteors** by tier, onto the nearest enemy in auto-aim range (`ActiveEnemyRegistry`), else 6 ahead, scattered within 2.5, 0.12s apart. No fireballs and no strong slash on release |
| **Damage** | Each impact deals damage directly (`MeleeAugmentUtility.DamageEnemiesInRadius`, ranged multiplier, Burn if Sear is owned), not through a hitbox, so switching element mid-fall still lands Fire damage |
| **Adds** | `FireMeteor.prefab` (script-free: a target circle on the ground that fills until the meteor lands; the weapon waits a serialized `meteorFallTime` that matches the clip) and a hitbox-free impact variant of the eruption effect |
| **Retires** | `up_fire_1.asset` (Fire_ChargeMelee) is deleted from the catalog; the enum value stays, marked retired. The dead cascade / strong-slash code and fields go (`strongCollider`, `strongEffectObject`, `chargeAnimNames`, `applyBurn`, cascade knobs, charge-tier melee scaling) |
| **Built** | `Assets/Visuals/Prefabs/Fire/FireMeteor.prefab` — a target circle the size of the blast (3.2 across = 2 × `meteorRadius`): faint orange zone, ink-rimmed orange ring that pops in, and a fill that grows to the rim over 0.45s as the meteor lands (`Animations/FireMeteor/FireMeteor_Telegraph` clip, 0.5s). Replaced a falling-comet draft after the 2026-11-15 playtest. `FireMeteorImpact.prefab` is a variant of FireEruptionBomb with the hitbox and collider removed |
| **Verified** | No augments, full hold on one staged enemy: 5 meteors fell (screenshot), the target took 192 = 4 meteors × 48 (8 base × 2 ranged × 1.5, doubled by element) — the fifth scattered outside 1.6. A plain tap still fires the 3-fireball burst (26.4). EditMode 105/105 |
| **Playtest** | Hold Fire (no augment needed) → release → 1–5 target circles appear round the nearest enemy, fill up, and explode |

### Commit 07 — Beams

| | |
|---|---|
| **Adds** | `UpgradeType.Fire_Beams`, `Fire_Cluster`; `arch_fire_beams.asset`; `BeamStrike` (static, `Assets/Scripts/Combat/`, ~30 lines: CircleCast along a direction, stop where the centre line meets an Arena wall, each enemy once → callback; places and Y-scales a pooled visual prefab). Its second user is commit 11. `FireBeam.prefab` (a cartoon jet of flame: flickering frames, gush-and-fade clip) |
| **Effect** | Tap fires a ray (length 9, width 0.35, 1.0× to every enemy on it) instead of the fireball burst; the weak sweep stays. Charge fires one big ray instead of meteors (length 14, width 0.8 / 1.2 / 1.6 and 1.5× / 2.5× / 3.5× by tier). Beam hits apply Burn when Sear is owned, so Sear isn't stranded. Beams beats Cluster if both |
| **Built** | `Prefabs/Fire/FireBeam.prefab`: a jet of flame, one sprite flipping between three SVG frames (`Visuals/Fire/Jet/`, ink rim → red → orange → yellow → white-hot core, three flame tongues) drawn 1.35× the hit width, plus an ember burst; `Animations/FireBeam/FireBeam_Flicker` 0.45s (gush out, flicker, thin and fade). Started as a laser of flat bands; restyled in review because it didn't read as fire. The wall stop is a centre-line ray: a full-width cast stopped a wide beam dead whenever the player stood beside a wall |
| **Verified** | Three staged enemies in a line (two Physical, one Lightning): the tap ray hit all three for 1× (16 / 16 / 8 after the element matrix), the full charge for 3.5× (56 / 56 / 28). A frame captured mid-flash shows the beam laid along the line |
| **Playtest** | Tap → a fire ray cuts through every enemy in line; hold → a fat beam |

### Commit 08 — Cluster bombs

| | |
|---|---|
| **Adds** | `arch_fire_cluster.asset`; `PlayerProjectile.SetOnImpact(Action<Vector2>?)`, cleared in `OnSpawned` and never set on the minis |
| **Effect** | Each fireball's impact splits into 3 mini homing fireballs (scale 0.6, 0.25×). Each meteor is followed 0.25s later by 3 smaller blasts in a ring of radius 1.4 (0.5× each), spawned in the same meteor coroutine |
| **Verified** | Three Physical enemies staged round a target: one tap dealt 62.4 total against a plain burst's 26.4 — the extra 36 is all nine sparks landing (8 × 0.25 × 2 each), split across the target and a neighbour. A one-meteor charge played four impacts at once: the meteor and its three-blast ring |
| **Playtest** | Fireballs burst into homing sparks; every meteor is chased by a ring of small blasts |

---

## D — Dark

### Commit 09 — Every Dark melee kill raises a shade

| | |
|---|---|
| **Adds** | `DarkWeapon.Execute(enemy, damage, kind)`: capture target, hit, clear; the one path that can raise |
| **Changes** | The blink-circle cut uses it, so its kills raise too ("execution with dark melee"). Every execution now visibly raises a shade: at the cap the oldest (and faintest) makes way, and shades keep their distance from each other with a soft push (they stay triggers, so they never shove the player) instead of rising on top of their killer |
| **Verified** | Two 1-HP enemies staged at the blink's landing: one charge release killed both and raised two shades (0 → 2). Added in review, after Horde raises looked random: six raises at a cap of 4 kept the newest four; three corpses executed on one spot spread to 0.77 of their touching distance within 2s |
| **Playtest** | Killing with the circle cut raises a shade |

### Commit 10 — Horde

| | |
|---|---|
| **Adds** | `UpgradeType.Dark_Horde`, `Dark_Abomination`; `arch_dark_horde.asset` |
| **Effect** | Shade kills raise new shades: a shade gets an owner reference only when Horde is owned and hits through `Execute` (still `feedsCombo: false`). Separate cap `hordeMaxLiveMinions` = 6 |
| **Verified** | With Horde granted through the blob: a tap killed a 1-HP enemy and raised a shade carrying the weapon reference; two 1-HP enemies placed on that shade died to it and rose too — 1 → 3 shades, all striking through `Execute` |
| **Playtest** | Your shades' kills raise more shades, up to 6 |

### Commit 11 — Abomination

| | |
|---|---|
| **Adds** | `arch_dark_abomination.asset`; `DarkBrute.prefab`, a **variant** of DarkShade (bigger, void-particle child, `drainSeconds` 20); `VoidRay.prefab` (a violet laser ray) |
| **Changes** | `DarkMinion` gains three opt-in options the brute variant turns on, with no subclass: `Feed(amount)` (adds health and re-seeks the drain animator so the fade stays in sync); `leashRadius` (only hunts enemies near the player, otherwise walks back to the player); `rayRange` (attacks the nearest enemy in range with `BeamStrike` + VoidRay every `attackInterval` instead of contact damage). Shades leave all three off |
| **Effect** | With Abomination, the first execution raises the brute (it keeps its own sprite: `Raise(null, …)`), and each later execution feeds it +35% health instead of raising a shade. Abomination beats Horde if both |
| **Built** | `Prefabs/Dark/DarkBrute.prefab` (DarkShade variant: ×3 size, wears the melee enemy's sprite, purple void aura with an ink rim, drain 20s, leash 6, ray range 7 every 1.2s) and `Prefabs/Dark/VoidRay.prefab` (a violet laser: flat bands + muzzle flare, its own `Animations/VoidRay/VoidRay_Flash` 0.3s width pulse) |
| **Verified** | Horde 48 / Abomination 51 appearances in 300 Elite rolls, then 0 / 0 after taking Abomination. Two executions → one brute, no shades. The brute's ray hit an enemy 4.5 away twice in 2.8s (2 × 8); an execution at half health fed it 0.50 → 0.85; it drains out over 20s. A frame captured on the ray shows the brute and its beam |
| **Playtest** | Your first execution raises one big brute that stays by you and zaps enemies with a purple ray; more kills heal it |

---

## I — Ice

### Commit 12 — Charge: spear rush

| | |
|---|---|
| **Adds** | `MeleeAugmentUtility.ClampToWall(origin, dir, distance, blockers)`, lifted from Dark's `ResolveBlinkDestination`, which now uses it. `IceWeapon : IMeleeChargeProvider` (Dark's small charge block, copied; max 0.8s) |
| **Effect** | Release rushes along the facing for `lerp(2.5, 6, charge)`, clamped to walls, over 0.22s (attack-speed scaled), with i-frames for the ride. The stretched spear hitbox rides in front: 2.2× + Chill. Cooldown 0.8. The rush direction is cached for hit effects (the `player` argument in `OnMeleeHit` is not the player). Also removes the leftover `Debug.Log("Attack physical")` |
| **Feel change** | A held press no longer thrusts on release; it rushes |
| **Verified** | Full charge into three staged enemies (Lightning, Fire, Ice) 2 / 3.6 / 5.2 ahead: the player rushed 6.49 (6 × the range stat) and every enemy took the rush hit — 35.2 / 8.8 / 8.8, i.e. 17.6 (8 × 2.2) through the element matrix. Cooldown 0.8. A frame mid-rush shows the spear leading |
| **Playtest** | Hold Ice → release → you charge spear-first through a line of enemies, chilling them |

### Commit 13 — Combo

| | |
|---|---|
| **Adds** | `UpgradeType.Ice_Combo`, `Ice_Zone`; `arch_ice_combo.asset` |
| **Effect** | Tap reach ×0.7 (through `StretchForward`), swing and cooldown ÷1.7. Charge becomes 4 jabs 0.09s apart along the facing (0.9× each, Chill) instead of the rush. Combo beats Zone if both |
| **Verified** | One Ice enemy 1.4 ahead: a Combo tap returned cooldown 0.441 against the plain tap's 0.750 (÷1.7), same 1.8× hit; the charge landed all four jabs — 14.4 = 4 × (8 × 0.9 × 0.5 same-element) — instead of rushing |
| **Playtest** | Shorter, much faster pokes; hold → a rapid four-jab flurry |

### Commit 14 — Zone

| | |
|---|---|
| **Adds** | `arch_ice_zone.asset` |
| **Effect** | Tap reach ×1.4. Rush hitbox width ×2.2, and every enemy it hits is shoved along the rush with the existing `EnemyController.ApplyPull(enemyPos + rushDir, force)`, so no new knockback API |
| **Tuned** | The spear box is already 3.96 wide, so the side test sits 3 out. `ApplyPull` moves an enemy only ~force × 0.06 inside its knockback window, so the shove is 60, not the 9 first written. A shoved enemy could drop out ahead of the moving hitbox and be run into again, so every rush now hits each enemy once (`rushHits`) — plain rushes included |
| **Verified** | Same staging, plain vs Zone rush: the enemy 3 to the side took 0 vs 35.2 (wider box); the one in the lane was thrown 1.36 vs 4.62 along the rush, hit once either way |
| **Playtest** | Longer thrusts; the rush bulldozes enemies out of your lane |

---

## W — Wind

### Commit 15 — Charge: boomerang fan

| | |
|---|---|
| **Adds** | `WindWeapon : IMeleeChargeProvider` (max 0.7s); `WindBoomerangFan.prefab` (melee `PlayerHitbox` + spin clip, fan art in the Wind palette) |
| **Effect** | Release throws the fan from a coroutine (no new component): out `lerp(4, 8, charge)` at speed 14, then back to the player. The collider toggles at the turn, so each enemy is hit once per leg. Every frame it calls the existing `ReflectProjectiles` around the fan, so shots it touches become darts |
| **While out** | `OnTap` and `OnCharge` both decline and the blade is hidden. `OnBuffEnd` stops the coroutine and releases the fan |
| **Feel change** | A held press no longer swings on release; it throws |
| **Built** | `Prefabs/Wind/WindBoomerangFan.prefab` (three ink-rimmed leaf blades round a hub, ×1.3; trigger + kinematic body + melee `PlayerHitbox`; `Animations/WindBoomerang/WindBoomerang_Spin` 0.3s loop) |
| **Verified** | Full charge at a staged enemy 4 ahead: the fan peaked 7.98 out, turned at 0.58s and was caught at 1.08s; the enemy took one cut going out (0.20s) and one coming back (0.73s), plus a dart from its own shot the fan turned. A tap while the fan was out returned 0. A frame mid-flight shows the fan |
| **Playtest** | Hold Wind → release → the fan sails out and back, cutting enemies both ways and turning shots into darts |

### Commit 16 — Enlarge

| | |
|---|---|
| **Adds** | `UpgradeType.Wind_Enlarge`, `Wind_Absorb`; `arch_wind_enlarge.asset` |
| **Effect** | Damage ×0.6; swing hitbox and effect ×2; reflect radius ×2; fan ×1.8 size and ×1.5 distance. Enlarge beats Absorb if both |
| **Verified** | Hit log on one staged enemy (seek-step off): at 3.5 the plain swing missed and the enlarged one connected; with Enlarge owned through the blob a swing dealt 9.6 against 16 plain (×0.6). The enlarged boomerang flew 11.95 at ×2.34 scale. Enlarge 42 → 0 Elite appearances once owned. A frame shows the doubled arc |
| **Playtest** | Huge, weaker swings and a giant boomerang |

### Commit 17 — Absorb

| | |
|---|---|
| **Adds** | `arch_wind_absorb.asset`; ghost variant of `WindSlashEffect` |
| **Effect** | `ReflectProjectiles` gets an `absorb` flag: shots are destroyed with no darts, and each block refreshes `empoweredUntil` to 4s. While empowered, every enemy hit by the swing **or** the fan is struck again 0.15s later by a wind-blade echo (ghost slash at the enemy, 0.6×). One path covers tap and charge. Over the player: "ECHO" while empowered (phase label) |
| **Built** | `Prefabs/Wind/WindEchoEffect.prefab`: a variant of WindSlashEffect at ×0.75 with every particle system washed pale and at 55% alpha |
| **Verified** | Absorb owned through the blob; an enemy arrow spawned in the fan: the swing consumed it, spawned no dart (0 → 0) and the phase label read "ECHO". The next swing on a staged enemy logged 16 then an echo of 9.6 (×0.6) 0.15s later |
| **Playtest** | Block shots → "ECHO" over you; for 4s every hit lands a ghostly second cut |

---

## Z — Lightning  *(stays mobile while sheathed — user decision)*

### Commit 18 — Hit intercept + Flow

| | |
|---|---|
| **Adds** | `IElementalWeapon.TryInterceptHit(PlayerController, HashSet<UpgradeType>) => false` (default member, mirrors `TryOverrideDash`), forwarded by `ElementManager` to the **active** weapon. `PlayerController.TakeDamage` calls it after the invincibility check; returning true negates the hit. The weapon grants i-frames before returning true, so one shotgun volley can't drain several charges in a frame. Enums `Lightning_Mirage`, `Lightning_Flow`; `arch_lightning_flow.asset` |
| **Fix** | The iaido destination uses `ClampToWall` (today it can end inside a wall; auto-counters would make that common) |
| **Flow** | Sheathed for 3s → primed: `ChargeProgress` fills over those 3s and the existing indicator pulses at max; phase label "COUNTER READY". A hit while primed is negated: face the nearest enemy, iaido dash, Empowered. No new prefab |
| **Verified** | Flow owned through the blob, i-frames cleared, real `PlayerController.TakeDamage` calls: 1s into the sheathe the ring read 0.33, no label, and a hit landed (184.4 → 179.4). At 3.3s the ring was full and pulsing, "COUNTER READY" showed, and two hits in the same frame were both negated (179.4 → 179.4); the player dashed 4.26 straight at the staged enemy (which took the iaido hit), came out unsheathed and Empowered |
| **Playtest** | Hold Lightning 3s → "COUNTER READY"; take a hit → you vanish into a counter-slash instead |

### Commit 19 — Mirage

| | |
|---|---|
| **Adds** | `arch_lightning_mirage.asset`; `MirageImages.prefab` (two ghost silhouettes either side of the player, shimmer clip), worn like the harp auras (follows position, not the player's attack rotation). Each ghost hides as it's spent; label "MIRAGE ×2" |
| **Effect** | A successful counter (passing through an attack during the iaido) sets images to 2. A hit with images left spends one: negated, 0.6s i-frames, face the nearest enemy, iaido dash. Reset in `OnBuffStart`/`OnBuffEnd`. Mirage beats Flow if both |
| **Built** | `Prefabs/Lightning/MirageImages.prefab`: two pale, see-through copies of the player sprite either side (each with the player's own `SpriteAligner`, so they stay upright as the player turns), `Animations/Mirage/Mirage_Shimmer` 0.6s alternating-alpha loop |
| **Fix** | The dodge that empowers the iaido never saw a shot met head-on: the dash slash is tagged ProjectileBlocking, so it destroyed anything on the line before the end-point check ran. The check is now swept — the whole path once at the start, then each frame's stretch. Head-on dodges empower now, which also makes the base kit's dodge reward reliable |
| **Verified** | Mirage 44 / Flow 32 appearances in 300 Elite rolls, then 0 / 0 after taking Mirage. Dashing past shots: images 2, "MIRAGE ×2" and both ghosts on screen (frame captured); three real hits then: negated + counter-dash (4.5), negated + counter-dash (4.2), landed (177 → 172), visual released. Head-on through a live shot: images 2 on 2 of 2 attempts; an empty dash grants none, and without Mirage a dodge empowers but leaves no images |
| **Playtest** | Dash through a shot → two ghosts appear; your next two hits are dodged with automatic counter-slashes |

### Commit 20 — Docs + final playtest list

`ElementSystem.md` (per-element kit + archetypes), `ShopSystem.md` (`ArchetypeStoreItem`, the lock), the
AGENTS.md table of contents entry, this doc's status table, and a final "what to playtest" summary.

---

## Decisions taken

1. Archetypes are offered only when the element is equipped; locked means **hidden**, not greyed.
2. **Diamond** tier, alongside the element upgrades. A per-asset tuning knob.
3. The Grand Chord leaves Light's base kit; it exists only through **Jackpot**, at 20% flat (raised from 8% after the first playtest; no crit stat
   exists to scale it with).
4. Earth's quick press keeps doing nothing (commit 04's choice stands).
5. Lightning stays mobile while sheathed; the dash follows the weapon indicator as today.
6. Existing element augments stay. Exception: `Fire_ChargeMelee` is retired, because the charge is now
   base kit.
7. Archetypes count toward their element's ultimate through the ledger (automatic).
8. **One new EditMode test only**, for logic: Cadenza's cycle (`HarpTune.NextInCycle`, in `HarpRollTest`).
   The lock is a one-line predicate over singletons, and asset correctness is checked through MCP (per the
   no-prefab-pinning rule). The suite (105) ran after every shop or augment change.

## Known adjacent issues (not fixed here, recorded so they aren't lost)

- ~~**5 of the 10 Diamond element upgrades do nothing today**~~ — **retired from the pool 2026-11-01**
  (user's call): Ice_EmpowerMelee, Ice_RangedChill, Wind_Windstorm, Wind_RendingGale and
  Lightning_Thunderstep all hang off the dead sword throw or cleave. Their assets moved to
  `Assets/Aaron/ScriptableObjects/Retired Augments/` (outside the catalog's folder, so Load From Folder
  won't pick them up) and their code is untouched, ready to reuse. Archetypes are now ~73% of Diamond cards.
- Melee/ranged hitbox damage routes to whichever element is active when it lands
  (`PlayerHitbox` → `ElementManager`); meteors avoid it by dealing damage directly.
- `ChainLightningProjectile` tags its damage as Ice.
- The Earth ballista actor (old commit 05) was never built.
- Enemy melee has no discrete hitbox, so the iaido can't counter it.
- Both siblings can show in the same offer (harmless: one pick). The debug menu can grant both (fixed
  priority handles it).
- **Archetype icons are stand-ins.** Fire, Ice, Lightning and Wind reuse their existing element-upgrade
  icons, Light uses tune glyphs (Grand Chord, Flurry), Dark uses the melee enemy sprite and Earth a plain
  circle. Art pass wanted.
- Shades (and now the brute) aren't cleaned up between nodes — existing behaviour, they just drain out.
- Element hits route to the element active *when they land*: a fan or meteor in the air at a swap — the
  fan is snapped back on swap, meteors deal damage directly, so neither is affected.

## Verification (every commit, through Unity MCP)

1. `refresh_unity` (compile) → `read_console types:["error"]` until zero errors.
2. Shop or augment changes → `run_tests` EditMode, all pass.
3. Play: `manage_editor play` → grant the archetype (`PlayerBlob.ReceiveItem` with the tagged id, or
   the debug menu) → set the element → drive taps and `BeginChargeAttack`/`ReleaseChargeAttack` through
   `execute_code` → read effects (damage, positions, counts) and take screenshots. Lock commits: 300
   `GetRandomItemsForExactTier(3, Elite)` rolls before and after granting.
4. Regression: tap and charge every other element once.
5. Update the status table, commit to `main` (no push).

## Quick reference — what to play after each commit

| After | Play this |
|---|---|
| 01 | Light never jackpots; take Jackpot → "JACKPOT!" ~1 in 5 taps |
| 02 | Cadenza: taps cycle in order; hold repeats the last tune; Jackpot gone from offers |
| 03 | *(superseded)* — base Earth bursts on the first enemy; pierce is Buster's |
| 04 | Gatling: hold → accelerating rock stream |
| 05 | Buster: giant rock pierces the line for double damage, bursts where it stops |
| 06 | Fire hold → meteors onto the nearest enemy |
| 07 | Beams: tap ray, charged fat beam |
| 08 | Cluster: fireballs split; meteors chased by small blasts |
| 09 | Dark circle-cut kills raise shades |
| 10 | Horde: shades raise shades (max 6) |
| 11 | Abomination: one brute, void ray, heals on kills |
| 12 | Ice hold → spear rush |
| 13 | Combo: fast short pokes, four-jab charge |
| 14 | Zone: long pokes, rush shoves enemies |
| 15 | Wind hold → boomerang fan |
| 16 | Enlarge: giant weak swings and fan |
| 17 | Absorb: block → "ECHO", second cuts |
| 18 | Flow: sheathe 3s → auto-counter a hit |
| 19 | Mirage: counter → two ghosts that eat hits |

---

## Final playtest list (what to try, in one sitting)

Grant archetypes from the debug menu (`` ` `` in play → Grant), or take them from Diamond offers.

**Base kit (no augments) — every element should feel finished**
- **Fire:** hold → release: 1 / 3 / 5 target circles fill up round the nearest enemy and explode. No augment needed any more.
- **Ice:** hold → release: rush spear-first through a line. A held press no longer thrusts on release.
- **Wind:** hold → release: the fan flies out and back; you can't swing until it returns.
- **Earth:** unchanged in kind — the charged rock bursts on the first enemy it hits (now Ming's 3-tier turret).
- **Dark:** circle-cut kills now raise shades too.
- **Light:** the Grand Chord no longer happens without Jackpot.
- **Lightning:** dashing *straight through* a shot now empowers reliably (it used to miss head-on).

**Archetypes** — take one, check its sibling never shows up again that run
| Element | Try this |
|---|---|
| Light | **Jackpot**: "JACKPOT!" ~1 tap in 5 · **Cadenza**: taps cycle in order, hold repeats the last tune |
| Earth | **Gatling**: hold → accelerating rock stream · **Buster**: huge rock that pierces the whole line for double damage |
| Fire | **Beams**: tap ray, charged fat beam · **Cluster**: fireballs pop into sparks, meteors chased by small blasts |
| Dark | **Horde**: shades raise shades (max 6) · **Abomination**: one big brute with a purple ray, heals on your kills |
| Ice | **Combo**: short fast pokes, four-jab charge · **Zone**: long pokes, the rush throws enemies down the lane |
| Wind | **Enlarge**: giant weaker swings and fan · **Absorb**: block shots → "ECHO", every hit cuts twice for 4s |
| Lightning | **Flow**: sheathe 3s → "COUNTER READY", the next hit is countered · **Mirage**: dash through a shot → two ghosts that each eat a hit |

**Feel questions worth answering:** is Diamond too rare for archetypes (now ~73% of Diamond cards, with the
dead element upgrades retired)? Is Jackpot's 20% right? Is Zone's shove (60) too strong? Does Gatling
out-damage the charged rock? Does Abomination's brute read as big enough?
