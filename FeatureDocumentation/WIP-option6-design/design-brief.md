# SwordGear — design under review: elements, archetypes, ultimates

## The game (facts, from the codebase)
- 2D top-down roguelite arena brawler (Unity). Branching node map; arenas of enemy waves; shops between.
- The player fights with a sword whose element is switched constantly with a quick "gear flick" (cheap, instant).
  Elements: Fire, Ice, Lightning, Wind, Earth, Dark, Light (+ Physical = no element).
- Enemies come in Physical / Fire / Ice / Lightning / Wind. A same-element hit does nothing (attunement); a damage
  matrix favours some matchups. Earth/Dark/Light are player-only.
- Each element has a tap attack and a hold-and-release charge attack. There is a normal dash (i-frames); weapons can
  already override the dash in code.
- Existing systems: element slots bought in shops; every augment carries an element tag counted by a ledger;
  ultimates (ScriptableObjects) with element requirements, overcharge levels from extra element points, charge
  filled by damage dealt. Two ultimates exist (Elemental Slash, Frost Wave). A combo/score system exists whose only
  real effect is a floor on post-level augment quality.
- The original team ultimate design: start run choosing 1 element from 3; each shop can buy +1 element slot
  (choose from 3), new ultimates / ultimate upgrades, regular augments; hitting enemies builds ultimate charge;
  ultimates unlocked by augments with element-affinity requirements (e.g. 1 Fire + 1 Lightning), stronger with more
  of those elements; ultimates do something with the weapon or the gear (giant charging sword, gear becomes a ring
  and the thrown sword bounces inside it, throw sword then big dash attack, slow-mo drawn path the sword follows,
  15s where melee casts all element attacks); most ultimates use under 3 elements — players are not expected to
  play around more than 3 elements.

## Constraints set by the designer (non-negotiable unless you make a very strong case)
1. Simple systems. Unify where possible. The combo system will be removed.
2. Any element combination must be valid. No element may need a specific partner element to unlock its kit.
3. Little or no new art (small team, one artist). Prefer reuse, tint, scale, timing, colour grading.
4. Every archetype pick must change how you PLAY, not just numbers. "Faster/bigger/more" archetypes were rejected.
5. The separate ultimate system (equippable, element requirements from augment sets) stays.
6. The designer dislikes: drawback/"oath" archetypes; tiered combat mechanics (tiers OK only as visuals);
   Catalysts that just add a number (e.g. "next element's hits apply Chill" was rejected as boring).
7. The designer likes: Anchor/Catalyst split; Pillar, Tailwind, Conductor; the Catalyst "pop-in" on switch-in;
   Anchor replacing BOTH dash and charge ("double down on the fantasy"); new dashes may beat the normal dash;
   arena mood shifting with element.

## The proposal (call it Option 6)
A run starts with one element and grows to about three. Each element has a complete base kit. Each element can
take ONE archetype: an Anchor (replaces its dash and charge with a purer version of the element) or a Catalyst
(does something when you switch in, leaves something behind when you switch out). One equipped ultimate on top,
charged by damage, unlocked by element points from everything you buy. Deep builds afford single-element
ultimates; wide builds afford multi-element ones. One gauge on screen (the ultimate).

Run: start 1 of 3 elements + its starter single-element ultimate. Shops offer: element slot (1 of 3, cap ~3);
archetype for an owned element (Anchor or Catalyst, never both; Catalysts only offered with 2+ elements);
ultimate (new or upgrade; equip one); augments (stats or element tweaks like Scorch; each tagged with an element).
Map node types set offer quality (replacing the combo floor).

Elements (base kits):
| Element | Tap | Charge | Status/hook |
| Fire | sweep + homing fireballs | 1–5 meteors on target circles | Burn (DoT) |
| Ice | spear thrust | lance stab, bonus vs Frozen and shatters | Chill; 3 stacks = Frozen (brief stun) |
| Lightning | quick slash | sheathe then release; timed release counters a hit | Static; 3 stacks arc to nearest |
| Wind | fan swing, pushes + reflects shots | curved boomerang dragging enemies | displacement |
| Earth | nothing (deliberate) | rooted turret rock, bursts on first enemy | knockback, breaks shots |
| Dark | arc swing | blink circle-cut | executions raise shades; shades always fight in your current element |
| Light | harp tune | strum several tunes | your last tune's effect lingers into your next element |

Anchors (replace dash + charge while that element is active):
Ice Glacier: Glide (long slide leaving chill patch) + Icicle Lance (thrown spear pins/freezes first enemy, returns on next tap).
Fire Inferno: Flame Wake (dash leaves burning strip) + Beam (fat flame jet).
Lightning Duelist: Flash Step (teleport to aim point, slash between) + Thunderclap (timed release counters and stuns nearby).
Wind Zephyr: Updraft (two dashes in a row, cutting) + Cyclone (fan orbits you, pulls in, reflects).
Earth Fortress: Shoulder Charge (knocks away, breaks shots) + Gatling (accelerating rock stream).
Dark Reaper: Shadow Swap (swap places with nearest shade) + Harvest (every shade bursts).
Light Virtuoso: Grace Note (dash plays a free tune) + Cadenza (tunes cycle in order).

Catalysts (the element's gear tooth lights after ~5 hits with it; while lit, switching IN triggers the pop-in, switching OUT spends it on a handoff):
Earth Pillar: in = rocks erupt around you; out = stone turret that fires in your NEW element.
Wind Tailwind: in = gust knocks enemies back; out = pulls enemies together, next element gets reach/knockback.
Lightning Conductor: in = dash-strike onto nearest enemy; out = static field that zaps enemies inside.
Ice Decoy: in = frost nova chills nearby; out = ice statue of you that enemies target, then shatters and freezes.
Fire Parting Shot: in = ring of flame; out = meteors where you were aiming.
Dark Mass Grave: in = shades blink to you and strike; out = recent corpses rise as shades.
Light Crescendo: in = a free tune; out = the Grand Chord dealing your new element's damage.

Ultimates: equip one; gauge fills from damage; needs element points; extra points overcharge it.
Element points: element slot +1; archetype +2; element augment +1; stat augment +1 to its tagged element (shown on card).
Single-element ultimates (e.g. needs 2 Ice): Absolute Zero, Firestorm, Thousand Cuts, Tornado, Avalanche (giant
piercing boulder), Abomination (summon a brute), Grand Chord. Each element has a starter one.
Multi-element: the original list above.
Arena mood: colour grade shifts toward the equipped ultimate's elements as its gauge fills (full gauge = full mood).
Combo removed. Elemental Slash stays until starters replace it.
