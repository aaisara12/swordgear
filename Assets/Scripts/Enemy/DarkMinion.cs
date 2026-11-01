#nullable enable

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A shade raised by a Dark execution. It hunts enemies, damages what it touches, and drains away.
/// </summary>
/// <remarks>
/// <b>It is not a converted enemy.</b> The executed enemy dies for real — a normal death, with its normal
/// FX, event and despawn — and this is a separate actor raised in its place wearing the dead enemy's
/// sprite. That choice removes the whole risk class the plan flagged around minions:
/// <list type="bullet">
/// <item>Wave clear counts <c>LevelLoader.activeEnemies</c> until the objects are destroyed, so a minion
/// that was still the enemy would hold the wave open forever. This one was never in that list.</item>
/// <item>The player's auto-aim reads <c>ActiveEnemyRegistry</c>, which a minion never joins — so the
/// pointer can't snap onto your own shade.</item>
/// <item>Nothing has to reliably neuter the enemy's own AI. There are 26 enemy prefabs with differing
/// attack and movement strategies, and disabling the right components on every one of them is exactly the
/// kind of thing that half-works.</item>
/// </list>
/// <para>
/// Its collider is a trigger and it is deliberately not tagged <c>Enemy</c>: triggers don't shove the
/// player around, and <c>PlayerHitbox</c> only reacts to that tag, so the player's own swings can't hit
/// their shade.
/// </para>
/// <para>
/// <b>Enemies ignore shades entirely.</b> A shade's only threat is its own constant health drain — the
/// necromancer's minions are borrowed time, not bodies to be fought over. That keeps the pressure on the
/// player to keep executing rather than on the enemies to clean up after them.
/// </para>
/// </remarks>
[RequireComponent(typeof(Rigidbody2D))]
public class DarkMinion : MonoBehaviour
{
    [SerializeField] private SpriteRenderer? spriteRenderer;
    [Tooltip("Plays the drain fade, authored in DarkShade_Drain.anim. Its speed is set from drainSeconds " +
             "so the fade and the health always run out together.")]
    [SerializeField] private Animator? animator;
    [SerializeField] private float moveSpeed = 4.5f;
    [Tooltip("Seconds between hits on the same target, so contact isn't a damage-per-frame blender.")]
    [SerializeField] private float attackInterval = 0.6f;
    [Tooltip("Scales the size inherited from the corpse. 1 matches the enemy it was raised from.")]
    [SerializeField] private float sizeMultiplier = 1f;
    [Tooltip("Seconds of constant health drain from fully raised to collapsed.")]
    [SerializeField] private float drainSeconds = 8f;
    [Tooltip("Shades step apart when closer than this, as a multiple of their two bodies' radii touching. " +
             "Without it a new shade rises right on its killer and the pair reads as one. 0 lets them stack.")]
    [SerializeField] private float personalSpace = 1f;

    [Header("Brute options (Dark's Abomination) — leave at 0 for a plain shade")]
    [Tooltip("When above 0, it stays by the player: it only hunts enemies within this distance of them, " +
             "and walks back to them otherwise.")]
    [SerializeField] private float leashRadius = 0f;
    [Tooltip("When above 0, it attacks the nearest enemy within this range with a ray every attackInterval " +
             "instead of by contact, standing still to fire.")]
    [SerializeField] private float rayRange = 0f;
    [SerializeField] private float rayWidth = 0.6f;
    [Tooltip("The ray's visual: authored one unit long and wide along +Y (see BeamStrike).")]
    [SerializeField] private GameObject? rayPrefab;
    [SerializeField] private float rayLifetime = 0.3f;
    [Tooltip("How close to the player it settles when there's nothing to hunt.")]
    [SerializeField] private float heelDistance = 1.5f;

    private float damage;
    // Normalised: 1 when raised, 0 when it collapses. Nothing but the drain ever lowers it.
    private float health;
    private float nextAttackTime;
    private EnemyController? target;
    private Rigidbody2D? body;

    // Set only with Dark's Horde archetype: the shade's blows then go through the weapon, so its kills
    // raise shades of their own.
    private DarkWeapon? owner;

    // Every raised shade (the brute too), so each can keep its distance from the rest.
    private static readonly List<DarkMinion> Raised = new List<DarkMinion>();
    private float bodyRadius = 0.5f;

    // The body's radius in the world: the collider's, at the size inherited from the corpse.
    private float Footprint => bodyRadius * Mathf.Abs(transform.lossyScale.x);

    private void Awake()
    {
        if (TryGetComponent(out CircleCollider2D circle))
        {
            bodyRadius = circle.radius;
        }

        if (animator == null)
        {
            Debug.LogError("DarkMinion: animator is null");
            return;
        }
    }

    private void OnEnable()
    {
        Raised.Add(this);
    }

    private void OnDisable()
    {
        Raised.Remove(this);
    }

    /// <summary>Raises the shade at full health, wearing the dead enemy's look and size.</summary>
    /// <param name="executor">The weapon to strike through, so this shade's kills raise more (Horde); null otherwise.</param>
    public void Raise(Sprite? corpseSprite, Vector3 corpseScale, float attackDamage, DarkWeapon? executor = null)
    {
        owner = executor;
        damage = attackDamage;
        health = 1f;
        nextAttackTime = 0f;
        target = null;

        body ??= GetComponent<Rigidbody2D>();
        body.linearVelocity = Vector2.zero;

        // Inherit the corpse's on-screen size. The sprite alone renders at its native scale, which for most
        // enemies is far smaller than they actually appear.
        // A zero scale keeps the prefab's own size (the brute is raised that way, wearing its own sprite).
        if (corpseScale.sqrMagnitude > 0.0001f)
        {
            transform.localScale = corpseScale * sizeMultiplier;
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            // Wearing the dead enemy's sprite is what sells "that one is fighting for you now" — the
            // shade is a different object, but it should not look like one.
            if (corpseSprite != null)
            {
                spriteRenderer.sprite = corpseSprite;
            }

            // Tint only: the drain clip owns alpha and leaves the colour channels alone.
            spriteRenderer.color = ElementVisualUtility.GetAccentColor(Element.Dark);
        }

        SyncDrainAnimation();
        StartCoroutine(Live());
    }

    /// <summary>Tops its health back up (Abomination: each new execution feeds the brute).</summary>
    public void Feed(float amount)
    {
        health = Mathf.Min(1f, health + amount);

        // Re-seek the drain fade to the new health so the two stay in step.
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.Play(0, 0, 1f - health);
        }
    }

    private IEnumerator Live()
    {
        while (health > 0f)
        {
            health -= Time.deltaTime / Mathf.Max(0.01f, drainSeconds);
            if (rayRange > 0f)
            {
                GuardAndFire();
            }
            else
            {
                Hunt();
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    /// <summary>
    /// The brute's step: hold position and fire at the nearest enemy in range of it (and, with a leash,
    /// near the player); with nothing to shoot, close on the nearest leashed enemy, else heel to the player.
    /// </summary>
    private void GuardAndFire()
    {
        body ??= GetComponent<Rigidbody2D>();
        Vector2 here = transform.position;

        if (TryGetLeashedTarget(rayRange, out EnemyController? inRange) && inRange != null)
        {
            body.linearVelocity = Vector2.zero;
            if (Time.time >= nextAttackTime && GameManager.Instance != null)
            {
                nextAttackTime = Time.time + attackInterval;
                Vector2 aim = (Vector2)inRange.transform.position - here;
                BeamStrike.Fire(here, aim, rayRange, rayWidth, rayPrefab, rayLifetime, enemy =>
                    enemy.TakeDamage(
                        GameManager.Instance.CalculateDamage(enemy.element, Element.Dark, damage),
                        new MoveType(Element.Dark, AttackKind.Ranged),
                        feedsCombo: false));
            }

            return;
        }

        Vector2 destination;
        if (TryGetLeashedTarget(Mathf.Infinity, out EnemyController? leashed) && leashed != null)
        {
            destination = leashed.transform.position;
        }
        else if (GameManager.Instance != null && GameManager.Instance.player != null
                 && Vector2.Distance(here, GameManager.Instance.player.transform.position) > heelDistance)
        {
            destination = GameManager.Instance.player.transform.position;
        }
        else
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 toward = destination - here;
        body.linearVelocity = toward.sqrMagnitude > 0.0001f ? toward.normalized * moveSpeed : Vector2.zero;
    }

    /// <summary>The nearest enemy within <paramref name="range"/> of this actor that is also inside the leash.</summary>
    private bool TryGetLeashedTarget(float range, out EnemyController? found)
    {
        found = null;
        float best = range;
        Vector2 here = transform.position;
        Vector2? player = GameManager.Instance != null && GameManager.Instance.player != null
            ? (Vector2)GameManager.Instance.player.transform.position
            : null;

        foreach (EnemyController enemy in ActiveEnemyRegistry.All)
        {
            if (enemy == null)
            {
                continue;
            }

            Vector2 at = enemy.transform.position;
            if (leashRadius > 0f && player.HasValue && Vector2.Distance(at, player.Value) > leashRadius)
            {
                continue;
            }

            float distance = Vector2.Distance(here, at);
            if (distance <= best)
            {
                best = distance;
                found = enemy;
            }
        }

        return found != null;
    }

    /// <summary>
    /// Restarts the drain fade and stretches it to last exactly <see cref="drainSeconds"/>.
    /// </summary>
    /// <remarks>
    /// The fade itself is authored in the editor (DarkShade_Drain.anim — eased to stay solid for most of
    /// the shade's life and thin over the last stretch). drainSeconds stays the gameplay source of truth;
    /// this only scales playback so retuning the drain can never leave the fade out of step with it.
    /// </remarks>
    private void SyncDrainAnimation()
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        float clipLength = clips.Length > 0 ? clips[0].length : drainSeconds;
        animator.speed = clipLength / Mathf.Max(0.01f, drainSeconds);
        animator.Play(0, 0, 0f);
    }

    /// <summary>
    /// Walks toward the nearest living enemy, re-picking every frame.
    /// </summary>
    /// <remarks>
    /// There is deliberately <b>no range limit</b> and no target loyalty: a shade always goes for whatever
    /// is closest to it right now, so it never strands itself chasing something across the arena while an
    /// enemy stands next to it, and never idles because everything drifted out of some radius.
    /// </remarks>
    private void Hunt()
    {
        body ??= GetComponent<Rigidbody2D>();
        Vector2 chase = Vector2.zero;
        if (ActiveEnemyRegistry.TryGetNearest(transform.position, Mathf.Infinity, out target, out _) && target != null)
        {
            Vector2 toTarget = (Vector2)target.transform.position - (Vector2)transform.position;
            chase = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.zero;
        }

        // Shades converge on the same nearest enemy, so without the push they'd pile into one spot.
        body.linearVelocity = Vector2.ClampMagnitude((chase + Separation()) * moveSpeed, moveSpeed);
    }

    /// <summary>
    /// The push away from every other shade overlapping this one, stronger the deeper the overlap: shades
    /// are triggers (so they never shove the player), and this is the only thing that keeps them apart.
    /// </summary>
    private Vector2 Separation()
    {
        Vector2 push = Vector2.zero;
        if (personalSpace <= 0f)
        {
            return push;
        }

        Vector2 here = transform.position;
        foreach (DarkMinion other in Raised)
        {
            if (other == this)
            {
                continue;
            }

            Vector2 away = here - (Vector2)other.transform.position;
            float space = (Footprint + other.Footprint) * personalSpace;
            float distance = away.magnitude;
            if (distance >= space)
            {
                continue;
            }

            // Dead on top of each other: any direction will do, the next frame sorts it out.
            Vector2 direction = distance > 0.0001f ? away / distance : Random.insideUnitCircle.normalized;

            // Stiff enough to hold its ground against the chase: shades all lean in on the same enemy, and a
            // push no stronger than that lets them squeeze back into a pile.
            push += direction * (3f * (1f - distance / space));
        }

        return push;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        // A ray-armed brute only fires; contact does nothing.
        if (rayRange > 0f || Time.time < nextAttackTime || !other.CompareTag("Enemy"))
        {
            return;
        }

        EnemyController? enemy = other.GetComponent<EnemyController>();
        if (enemy == null || GameManager.Instance == null)
        {
            return;
        }

        nextAttackTime = Time.time + attackInterval;

        // feedsCombo:false, matching how DoT ticks are treated: the shade acts on its own, so its kills
        // must not keep the player's combo alive or charge their ultimate while they do nothing.
        if (owner != null)
        {
            owner.Execute(enemy, damage, AttackKind.MeleeStrike, feedsCombo: false);
            return;
        }

        enemy.TakeDamage(
            GameManager.Instance.CalculateDamage(enemy.element, Element.Dark, damage),
            new MoveType(Element.Dark, AttackKind.MeleeStrike),
            applyImpactFeel: true,
            feedsCombo: false);
    }
}
