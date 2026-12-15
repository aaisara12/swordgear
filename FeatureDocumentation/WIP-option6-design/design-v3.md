# Option 6 — v3 (changes on top of design-v2.md after round 2)

Verified fact correction: the gear flick is a drag-and-release on the AIM stick (PlayerGameplayInputManager →
DoAimedAttackInDirection → GrabElementFromGear; a release in the inner zone is the attack). The MOVE stick stays free
during a flick.

Everything in v2 stands except these changes:

1. **Base dash for every element (blocker from systems + red team).** Re-flicking the element you're already on is a
   plain dash for every element: short, i-frames, no element effect, ~0.9s cooldown. An Anchor REPLACES it, in its own
   element only, with that element's special dash on the same cooldown; Anchor dashes may beat the plain one. Catalyst
   builds keep the plain dash, so the Anchor is a playstyle choice, not a must-buy dodge.

2. **Dash direction (blocker from UX + red team).** The dash goes where the MOVE stick points at the moment of the
   re-flick (it's free, since the flick is on the aim stick); standing still → the current facing. Tooltip: "dash goes
   where you're running." A re-flick is intercepted BEFORE the normal switch runs: no re-imbue, no OnBuffEnd/Start, no
   switch effects, no OnSwitch (production). Mis-flick guard: a re-flick must land within ~60% of the slot's angular
   width. The vertical slice's first test: can you dodge a chosen attack in any direction, fast enough, without false
   dashes? Fallback if not: a dedicated dash input.
   Dark Reaper's Shadow Swap follows the same contract: swap with the nearest shade within a ~60° cone of the movement
   direction, else blink in the movement direction.

3. **Overcharge (blocker from systems).** The requirement only gates unlocking. Overcharge = +1 level per 3 element
   points summed across the ultimate's elements, the same step for every ultimate, capped. Overcharge only scales the
   ultimate's existing effect continuously (damage, size, duration) — it never unlocks new behaviour (designer: no
   combat tiers). Discrete steps exist only in the pips and mood intensity. Cards show the cap; at the cap, shop cards
   stop showing "+pip".

4. **Crescendo (blocker from UX; also flagged by red team + production).** Handoff = a harp left where you stood that
   plays your last tune's effect in a small area for a few seconds (a leftover object, status/effect only). Pop-in = a
   free tune. Light's base linger stays on the player, so the two no longer duplicate.

5. **Cold Snap order swapped (red team).** Leave = every Chilled enemy freezes. Return = every Frozen enemy shatters
   in a burst (consumes Frozen). Set up, come back, cash in.

6. **Status cash-ins consume the status (systems).** Parting Shot's "every burning enemy bursts" consumes Burn; Cold
   Snap's shatter consumes Frozen.

7. **"Separate attack" = one button press (systems).** One tap or one charge release counts once toward a Catalyst's
   5; fireball homing, Static arcs, turret shots, shades and leftovers never count.

8. **v4 — both events fire, staggered (replaces "one event per flick").** Red team showed the deferral rule starves
   pop-ins forever in an A↔B Catalyst build (each flick fires a handoff and defers the other's pop-in). Now: if one
   flick fires a handoff (leaving A) and a pop-in (arriving B), the handoff fires immediately and leaves its object
   where you stood; the pop-in fires ~0.25s later, centred on you. Different place, a beat apart, so the screen stays
   readable. At most one pop-in per flick.

9. **Node entry (UX).** Entering a node resets you to Physical; that reset is NOT "leaving" (no handoff). Lit arcs and
   armed pop-ins carry across nodes, so you can open an arena with a pop-in.
