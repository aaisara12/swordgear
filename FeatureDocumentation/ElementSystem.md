# Element System

## Purpose
Tracks the player's active damage element and computes elemental interaction multipliers between attacker and defender elements.

---

## Key Scripts

| Script | Path |
|---|---|
| `ElementManager` | `Assets/Scripts/ElementManager.cs` |
| `ElementalInteractions` | `Assets/ElementalInteractions.cs` |
| `Embue` | `Assets/Embue.cs` |
| `FireEmbue` | `Assets/FireEmbue.cs` |
| `IceEmbue` | `Assets/IceEmbue.cs` |
| `LightningEmbue` | `Assets/LightningEmbue.cs` |
| `FireMelee` | `Assets/Scripts/FireMelee.cs` |
| `IceChillField` | `Assets/Scripts/IceChillField.cs` |
| `LightningMelee` | `Assets/Scripts/LightningMelee.cs` |

---

## Element Enum

```csharp
public enum Element { Physical, Fire, Ice, Lightning, Wind, Earth, Dark, Light }
```

Values are serialized as ints into prefabs and `.asset` files — **only ever append**. Inserting a value
silently remaps every existing reference to the elements after it.

Earth, Dark and Light are **player-only** (no enemy variants) and currently neutral in the damage matrix.
See [ElementExpansionPlan.md](ElementExpansionPlan.md).

---

## ElementManager

A singleton (`ElementManager.Instance`) that stores the current active element and fires a static event when it changes:

```csharp
public static event Action<Element>? OnActiveElementChanged;
public void SetActiveElement(Element element);
```

`GameManager.currentElement` is the primary setter — it delegates to `ElementManager.SetActiveElement`.

---

## Elemental Interactions

`ElementalInteractions.interactionMatrix` is a `Dictionary<Element, Dictionary<Element, float>>` where `[attacker][defender]` returns a damage multiplier. This is used in `GameManager.CalculateDamage`.

Read it through `ElementalInteractions.GetMultiplier(attacker, defender)`, never by indexing the matrix
directly — the table is sparse, and a missing pair resolves to `NeutralMultiplier` (1×) instead of
throwing `KeyNotFoundException` mid-combat. Adding a row is how an element opts into the matrix.

---

## Embue System

The gear flick (`GearManager.TryGrantElementFromDirection`) and the legacy Embue pickups call `GameManager.Instance.ApplyEmpowerment(element, multiplier)`, which sets the active element. An imbue doesn't time out: it lasts until the next one replaces it, or until the player enters a new node — `PlayerGameplayManager.SpawnPawnAtLocation` (each arena, the tutorial) calls `GameManager.ClearEmpowerment()`, which puts the player back on `Element.Physical`.

---

## Weapon Implementations

Located in `Assets/Scripts/Weapon Implementations/`, one `<Element>Weapon` each, all implementing
`IElementalWeapon` (tap, hold, release — a release arrives as `OnTap`, told apart by the weapon's own
charging state). Optional capabilities: `IMeleeChargeProvider` (charge indicator), `IAimLockProvider`
(root + movement stick aims), and the default members `ChargePhaseLabel` (text over the player),
`TryOverrideDash` and `TryInterceptHit` (negate an incoming hit — asked of the active weapon only).

| Element | Tap | Charge | Archetypes (one per run, see below) |
|---|---|---|---|
| Fire — spellblade | weak sweep + 3 homing fireballs | 1 / 3 / 5 meteors onto the nearest enemy | **Beams** (flame jets instead) · **Cluster** (fireballs split, meteors chased by blasts) |
| Ice — spear | slow long thrust, chills | rush spear-first down the facing | **Combo** (short fast pokes, 4-jab charge) · **Zone** (long pokes, wide shoving rush) |
| Lightning — katana | 2-hit combo | sheathe; release iaido-dashes, dashing through an attack empowers | **Mirage** (counter → 2 images that eat hits) · **Flow** (sheathed 3s → auto-counter) |
| Wind — fan | swing that reflects shots as darts | boomerang fan, out and back | **Enlarge** (huge, weaker) · **Absorb** (block shots → echo hits) |
| Earth — ballista | none (by design) | root, build the turret, charge a rock that bursts on the first enemy (3 tiers) | **Gatling** (accelerating rock stream) · **Buster** (huge rock that pierces the line, ×2) |
| Dark — scythe | arc swing | blink + circle cut | **Horde** (shades raise shades) · **Abomination** (one brute with a void ray) |
| Light — harp | a random tune | strum 2–5 tunes | **Jackpot** (the Grand Chord can fire, 20%) · **Cadenza** (tunes cycle; charge repeats the last) |

Archetypes are ordinary `UpgradeType`s that the weapon branches on (`upgrades.Contains(...)`); taking
one hides its sibling (see ShopSystem.md → Archetypes). Shared pieces: `BeamStrike` (instant ray, Fire +
the Dark brute), `PlayerProjectile.EnablePierce` / `SetOnImpact`, `MeleeAugmentUtility.ClampToWall`.
Full design and per-commit verification: [ArchetypePlan.md](ArchetypePlan.md).

**Scorch** (`Fire_Scorch`, a Diamond Fire augment, not an archetype) makes every Fire hit leave burning
floor in its own shape: a crescent under the sweep, a strip along a beam, a circle where a fireball, spark,
meteor or blast lands. Each patch is a pooled `ScorchedGround` prefab authored as a unit circle or unit box
and sized by the spawner, so the burning area is the hit's own footprint. It refreshes Burn on every enemy
standing on it (Burn refreshes rather than stacks, so overlapping patches don't multiply). The look is
SVG art in `Visuals/Fire/Scorch/` and one shared colour clip, `FireScorch_Smoulder`.
