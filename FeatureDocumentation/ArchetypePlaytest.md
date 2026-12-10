# Archetype playtest — what to try, what I found, what I need from you

*Prepared 2026-12-09 while you were away. Untracked file. Delete it or commit it, your call.*

## What I checked

| Check | Result |
|---|---|
| Fresh compile of tip `ae948cf` | Clean |
| EditMode suite | **105 / 105 pass** |
| Play-mode sweep: every element's tap + full charge, base kit → first archetype → second (+ Scorch) | **0 errors / exceptions** across 22 steps |
| Same sweep on open floor, enemy placed along the aim | Every element connects on tap and charge (Earth's tap does nothing, by design) |
| Code review of all 27 commits (4 parallel reviewers, then I verified the top findings myself) | 2 real bugs, a handful of risks, see below |
| Serialized wiring: all 14 archetype assets, enum ints, siblings, CoreSystems prefab refs | All correct |

---

## How to test fast

1. Play from **BootUp** → Play → first node.
2. Press `` ` `` for the debug menu → **Grant** the archetype you want. Imbue the element from the same menu, or pick it up in-run.
3. A sibling pair can't both be owned outside the debug menu, so restart the run between siblings. Otherwise the fixed priority hides one of them.

Rough order, about 15 minutes in total. You've reviewed 01–10, so start at 11.

### Commits still to walk through

| # | Grant | Do this | You should see |
|---|---|---|---|
| 11 | Dark **Abomination** | Kill something with a Dark hit | One big brute (melee-enemy sprite, purple aura) appears and stays near you. It zaps enemies within ~7 with a violet ray every ~1.2s. Later kills **heal** it instead of raising shades. It fades out over 20s |
| 12 | *(none)* Ice | Hold → release | You rush spear-first ~2.5–6 along your facing and chill everything you pass. The rush stops at walls |
| 13 | Ice **Combo** | Tap repeatedly; then hold → release | Short, fast pokes (~1.7× rate). The charge is a 4-jab flurry, not a rush |
| 14 | Ice **Zone** *(new run)* | Tap; then rush into a group | Longer pokes. The rush is wider and **throws enemies down your lane** |
| 15 | *(none)* Wind | Hold → release | The fan flies out (4–8) and back, cutting on both legs and turning shots into darts. You can't swing until you catch it |
| 16 | Wind **Enlarge** | Swing; throw | Huge, weaker swings (×0.6 damage), and the fan is giant and flies farther |
| 17 | Wind **Absorb** *(new run)* | Stand in front of a shooter and swing at its shots | Shots vanish (no darts) and "ECHO" appears over you. For 4s every hit lands a ghost second cut |
| 18 | Lightning **Flow** | Hold (sheathe) 3s, then let something hit you | The ring fills, then "COUNTER READY". The hit is negated, you snap to the nearest enemy and counter-slash, and you come out Empowered |
| 19 | Lightning **Mirage** *(new run)* | Dash **through** an enemy shot | Two ghosts appear at your sides and "MIRAGE ×2" shows. Each of your next two hits is negated with an auto counter-slash |
| on top | Earth **Buster** | Hold a full charge into a line | A giant rock **pierces** the whole line for double damage, then bursts. A plain Earth rock should burst on the **first** enemy |
| on top | Fire **Scorch** | Tap, hold, try it with Beams or Cluster | Each Fire hit leaves burning floor in its own shape: sweep arc, beam strip, meteor circle |

### Base-kit regression check (2 min)
Without any archetypes: Fire hold → target circles + meteors · Dark circle-cut kills raise shades · Light never jackpots · Lightning dash *straight through* a shot → Empowered.

### Things to look for while you play (flagged in review, not yet confirmed by eye)
- **Mirage ghosts**: do they stay at your left and right, or swing round to front and back when you attack sideways? Reading the code suggests they swing.
- **Horde**: in a big pile, does one kill sometimes raise 2–3 shades at once? (Bug 1 below.)
- **Wind fan + ultimate**: throw the fan and trigger the ult before it returns. Does the floating weapon reappear mid-ult?
- **Ice rush / Dark blink near low cover**: can you rush *through* a low wall?

---

## Bugs — ✅ both fixed 2026-12-09 (`9c2c120`, `3fe305d`, unpushed), verified in play

Bug 1, after the fix: three same-frame lethal hits produce 1 death, where they used to produce 3. Bug 2, after the fix: an Empowered dash through a shot restocks 2 images, and the Empower isn't extended.

1. **One enemy can "die" several times in the same frame.** This is a pre-existing hole in `EnemyController.TakeDamage`: there's no dead check, and `Destroy` only lands at the end of the frame. **I confirmed it in play: three same-frame lethal hits fired three death events.**
   - The archetypes make it common. Horde shades crowd one target, so each overlapping shade's hit counts as a kill. That raises extra shades, double-feeds Abomination's brute, and pays the combo kill bonus more than once.
   - **Fix:** a 2-line `isDead` guard. It touches every enemy death, so I didn't do it unasked.
2. **Mirage never refills while you're Empowered.** The dodge check is skipped whenever `IsEmpowered` is true (`LightningWeapon.cs` iaido). Spending an image auto-counters and Empowers you, so for the next 5s dashing through shots grants no new images. That works against the archetype's loop.
   - **Fix:** let the dodge check run for the images even when Empowered, and keep the Empower refresh as it is.

## Risks / smaller issues (worth knowing, mostly cheap)
- **Rush and blink ignore low walls.** Ice's rush and Dark's blink clamp only against `Arena` walls. If `LowWall` should block the player, both can pass through low cover.
- **Shade, Horde and brute kills feed the combo.** `feedsCombo:false` only gates the *hit* event, and the combo also listens to *deaths*. The code comment says shade kills shouldn't feed it, so either the comment or the behaviour is wrong.
- **Swapping element mid-rush or mid-flurry.** The rush keeps moving you, but its hits go to the new element's weapon. Under Dark, those hits become executions.
- **Meteors can land after a scene change.** A meteor still falling at the moment of transition lands about 1s into the next scene, at the old coordinates.
- **Cluster sparks near walls.** A fireball that hits a wall spawns its ring of sparks partly inside or past the wall.
- **Scorch:**
  - It refreshes Burn to its own (shorter) duration, which can *shorten* a Sear burn.
  - Small patches (fireball 0.6, spark 0.36) may miss the very enemy that was hit, since the check uses the enemy's centre.
  - Cluster + Scorch can leave ~40 live patches. They're bounded, but worth a profiler glance.
- **Gatling fires slower at low frame rates.** The interval re-bases each shot, so it's ~25% slower at 30fps.
- **Buster's double damage covers the rock's whole width**, not just "the centre line" as documented.
- **Line endings on `PlayerController.cs`.** The merge left it with mixed CRLF/LF and a BOM, which makes its diff look like 2,400 lines when only 17 changed. A normalise commit would stop future merge noise.

---

## Questions for you

**Bugs**: ~~1. multiple-death fix~~ ~~2. Mirage refill~~ (both done)

**Design**

3. Should shade, Horde-chain and brute kills count toward the **combo**? (Today they do; the comment says they shouldn't.)
4. Should Ice's rush and Dark's blink **stop at low walls**, or is crossing low cover intended?
5. **Cadenza** restarts from the first tune every time you re-imbue Light. Keep that, or carry the cycle through the run?
6. **Gatling** keeps auto-aiming onto the nearest enemy mid-stream. Keep the sticky stream, or follow the raw stick?
7. **Brute** targets the nearest enemy even through walls (its ray stops at the wall and it doesn't reposition). Should it need line of sight?
8. Should the brute's own ray kills heal it? Today only *your* executions do.
9. **Scorch:** should it also cover the Cleave and the thrown sword's Fire hit? And should a fireball that times out (no hit) still scorch or split?
10. **Fireballs and sparks** don't apply Burn with Sear, but meteors and beams do. Intended?
11. **Flow** fires its counter while you're still holding; on release you then get a normal tap. Intended?
12. Should **Mirage images** survive a node change? (Today they're wiped.)
13. **Wind:** a tap while the fan is out is silently eaten. Should it do something, like an "empty hand" cue?

**Carry-overs from the plan doc**

14. Archetypes are now ~73% of Diamond cards. Is Diamond the right tier?
15. Tuning knobs: Jackpot 20%, Zone shove 60, Gatling rate. Any changes after playing?
16. Cluster (08) felt "a bit weird". Revisit now or later?
17. The four `backup/before-*` branches are local-only. OK to delete them now that everything is pushed?
