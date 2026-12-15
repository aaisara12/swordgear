# Option 6 — v2 (after round 1 of review)

Context and designer constraints are unchanged (see design-brief.md). New codebase fact found in round 1 and verified:
**the game currently has no reachable dash** — the dash code only runs in the SwordThrown state, which nothing sets
since the sword throw was removed. Both stick releases are taken (move-stick release = gear flick, attack stick =
tap/charge).

## What changed from v1 and why
1. **Catalyst cycle rewritten** (UX + systems: the v1 pop-in could never fire; the naive fix allowed flick-spam).
2. **At most ONE Anchor per run** (red team + UX + systems: three Anchors broke the "go deep" fantasy and dash
   muscle memory; in practice players would Anchor their main and Catalyst the rest anyway).
3. **The Anchor dash is a new verb, triggered by re-flicking the element you're already on** (production: there is
   no dash to replace; re-flicking the active element is a free gesture that only exists while that element is
   active). It travels in your movement direction, with i-frames.
4. **Element points simplified** (all four): only elements you own earn points; overcharge counts the SUM of points
   across an ultimate's elements (not the scarcest); starters need 1 point; no separate "ultimate upgrade" items;
   requirement pips are shown on every ultimate card and on shop cards that add a pip.
5. **One job per layer** (red team): Catalyst handoffs no longer reuse ultimate payoffs (no meteors in Parting
   Shot, no Grand Chord in Crescendo).
6. **Fantasy fixes** (red team): Ice Catalyst is now Cold Snap (cashes in freeze), Tailwind leaves a vortex instead
   of a number buff, Wind's Anchor dash carries enemies, Inferno's Beam ignites the floor.
7. **Leftovers are self-contained and capped** (production + systems): each Catalyst can have one leftover object
   at a time; leftovers deal damage directly and apply only a status, never run your kit (no executions, tunes).
8. **Cheaper substitutions** (production): Decoy's taunt cut (needed enemy retargeting in ~33 places); Pillar reuses
   the Earth turret firing a tinted rock; Icicle Lance reuses the old sword-throw/lodge/recall code and FX; shades
   keep Dark damage but apply your current element's status (avoids attunement dead zones).
9. **Early game** (UX + systems): starting pool is the four enemy elements (Fire, Ice, Lightning, Wind); every shop
   offers an element slot until you own 3.

## The v2 design

**Run.** Choose 1 of 4 starting elements (Fire/Ice/Lightning/Wind) and get its starter ultimate (needs 1 point).
Every shop offers: an element slot until you own 3 (choose 1 of 3, any of the 7); archetypes for owned elements;
ultimates (swap your equipped one); element-tagged augments. Map node types set offer quality; combo removed.

**Elements (base kits)** — unchanged from v1: Fire Burn; Ice Chill→Frozen (3 stacks), lance charge shatters;
Lightning Static (3 stacks arc), timed sheathe release counters; Wind push/reflect + curved boomerang; Earth no tap,
rooted turret rock; Dark executions raise shades (shades apply your current element's status); Light tunes, last
tune's effect lingers into your next element (designer's call; kept).

**Archetypes.** Each owned element may take one archetype: an Anchor or a Catalyst. At most one Anchor per run.
Catalysts need 2+ owned elements.

*Anchor* — while that element is active: re-flick it on the gear to dash (new verb, movement direction, i-frames),
and its charge is replaced.
| Element | Dash (re-flick) | Charge |
| Ice Glacier | Glide: slide that leaves a chill patch | Icicle Lance: thrown spear pins + freezes first enemy; tap recalls it |
| Fire Inferno | Flame Wake: leaves a burning strip | Beam: flame jet that ignites the floor along its line |
| Lightning Duelist | Flash Step: blink a short distance, slashing what you pass | Thunderclap: timed release counters and stuns nearby |
| Wind Zephyr | Gale Carry: dash through enemies and carry them, drop them where you stop | Cyclone: fan orbits you, pulls in, reflects |
| Earth Fortress | Shoulder Charge: knocks enemies away, breaks shots | Gatling: accelerating rock stream |
| Dark Reaper | Shadow Swap with nearest shade (normal blink if none) | Harvest: every shade bursts |
| Light Virtuoso | Grace Note: dash plays a free tune | Cadenza: tunes cycle in order |

*Catalyst* — one charge, a three-beat cycle:
1. **Earn:** land 5 separate attacks with that element → its gear arc lights (and the sword pulses its colour).
2. **Leave:** switching away while lit fires the **handoff** and arms the pop-in.
3. **Return:** switching back fires the **pop-in**. Then earn it again.
Each Catalyst has at most one leftover object alive; a new one replaces the old.
| Element | Handoff (leave) | Pop-in (return) |
| Earth Pillar | stone turret firing tinted rocks that apply your new element's status | rocks erupt around you |
| Wind Tailwind | a vortex that keeps pulling enemies to a point for a few seconds | a gust knocks enemies back |
| Lightning Conductor | a static field that zaps enemies inside | dash-strike onto the nearest enemy |
| Ice Cold Snap | every Frozen enemy shatters in a burst | every Chilled enemy freezes instantly |
| Fire Parting Shot | every burning enemy bursts | a ring of flame |
| Dark Mass Grave | recent corpses rise as shades | your shades blink to you and strike |
| Light Crescendo | your last tune replays in your new element | a free tune |

**Ultimates.** Equip one; gauge fills from damage. Element points: slot +1, archetype +2, augment +1 (augments are
only ever tagged with elements you own). Requirement met = unlocked; overcharge = total points in the ultimate's
elements ÷ requirement total − 1, capped. Pips on cards make this visible.
Single-element (built from existing pieces): Firestorm, Absolute Zero (Frost Wave), Thousand Cuts (chained iaido),
Tornado, Avalanche (giant piercing boulder), Abomination (the brute), Grand Chord. First multi-element ultimates: two
from the original list (e.g. throw-then-dash-strike, the giant charging sword); the gear-ring and drawn-path ones later.

**Arena mood** follows the ultimate gauge toward the equipped ultimate's elements, capped in strength so enemy element
colours stay readable.

**Build order (production):** re-flick dash + OnSwitch(from,to) hook + node-entry filter → gear-arc lit state →
vertical slice (start Fire/Lightning/Ice; Inferno Anchor, Conductor Catalyst, Chill→Frozen, Firestorm) → element
slots + start pick + combo removal → remaining Anchors → remaining Catalysts → ultimates → arena mood → icons.
