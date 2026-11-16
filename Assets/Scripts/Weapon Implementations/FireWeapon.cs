using System.Collections.Generic;
using System.Collections;
using UnityEngine;

/// <summary>
/// Fire is the gun of the set — a spellblade. Every strike is a deliberately weak melee sweep that also
/// launches a burst of homing fireballs, so the damage lives in the projectiles, not the blade. The
/// charge calls meteors down onto the nearest enemy: one, three or five by how long it was held.
/// <para>
/// Archetypes: <b>Beams</b> trades the fireballs and meteors for instant rays; <b>Cluster</b> splits
/// fireballs into homing sparks and chases each meteor with smaller blasts. Beams wins if both are owned.
/// </para>
/// <para>
/// <b>Scorch</b> (augment): every hit above leaves burning floor in its own shape (<see cref="ScorchedGround"/>).
/// </para>
/// </summary>
/// <remarks>
/// The charge is base kit, no upgrade needed (it used to sit behind <c>Fire_ChargeMelee</c>, now retired).
/// Meteors deal their damage directly when they land rather than through a hitbox, so switching element
/// while one is still falling can't hand its hit to whichever weapon is active by then.
/// </remarks>
public class FireWeapon : MonoBehaviour, IElementalWeapon, IMeleeChargeProvider
{
    [SerializeField] private GameObject weaponCollider;
    [SerializeField] private float swingDuration = 0.5f;
    [SerializeField] private float distanceFromPlayer = 0.5f;
    [SerializeField] private float maxChargeTime = 1f;
    [SerializeField] private float meleeCooldown = 0.3f;
    [SerializeField] private GameObject weakEffectObject;

    [Header("Spellblade Burst")]
    [Tooltip("Scales the melee sweep's damage. Fire's blade is a delivery system, not the damage source.")]
    [SerializeField] private float meleeDamageMultiplier = 0.35f;
    [SerializeField] private GameObject fireballPrefab;
    [SerializeField] private int fireballsPerBurst = 3;
    [Tooltip("Delay between fireballs in a burst, so it reads as a burst rather than a shotgun.")]
    [SerializeField] private float fireballInterval = 0.07f;
    [Tooltip("Total spread of the burst, in degrees, centred on the player's facing.")]
    [SerializeField] private float fireballSpreadAngle = 22f;
    [SerializeField] private float fireballSpeed = 9f;
    [SerializeField] private float fireballSpawnOffset = 0.6f;
    [SerializeField] private float fireballDamageMultiplier = 0.55f;
    [Tooltip("Degrees per second the fireball can turn toward its target. Lower = wider, lazier arcs.")]
    [SerializeField] private float fireballHomingTurnRate = 240f;

    [Header("Charge — Meteors")]
    [Tooltip("The landing marker: a target circle sized to meteorRadius that fills up until the meteor hits, " +
             "authored in its own clip. No script.")]
    [SerializeField] private GameObject meteorPrefab;
    [Tooltip("The burst where a meteor lands. Visual only — the damage is dealt here, in code.")]
    [SerializeField] private GameObject meteorImpactPrefab;
    [Tooltip("Meteors called by a release, by charge tier: under half a charge, at least half, full.")]
    [SerializeField] private int[] meteorsPerTier = { 1, 3, 5 };
    [Tooltip("Seconds from the target circle appearing to the meteor landing. Match the circle's fill in its clip.")]
    [SerializeField] private float meteorFallTime = 0.45f;
    [Tooltip("Seconds before the target circle returns to the pool. Match its clip length.")]
    [SerializeField] private float meteorLifetime = 0.5f;
    [SerializeField] private float meteorInterval = 0.12f;
    [Tooltip("How far the extra meteors scatter around the target.")]
    [SerializeField] private float meteorScatterRadius = 2.5f;
    [Tooltip("Where meteors land with no enemy in auto-aim range: this far ahead of the player.")]
    [SerializeField] private float meteorFallbackDistance = 6f;
    [SerializeField] private float meteorRadius = 1.6f;
    [Tooltip("× base damage × the ranged multiplier, to every enemy within meteorRadius of the landing.")]
    [SerializeField] private float meteorDamageMultiplier = 1.5f;
    [SerializeField] private int meteorBurnTicks = 3;
    [SerializeField] private float chargeCooldown = 0.6f;

    [Header("Archetype — Beams (Fire_Beams)")]
    [Tooltip("The jet of flame: authored one unit long and wide along +Y, its gush and flicker in its own clip.")]
    [SerializeField] private GameObject beamPrefab;
    [Tooltip("Seconds before a beam returns to the pool. Match the beam's clip length.")]
    [SerializeField] private float beamLifetime = 0.45f;
    [SerializeField] private float beamOriginOffset = 0.4f;
    [SerializeField] private float tapBeamLength = 9f;
    [SerializeField] private float tapBeamWidth = 0.35f;
    [Tooltip("× base damage, to every enemy on the tap's ray.")]
    [SerializeField] private float tapBeamDamageMultiplier = 1f;
    [SerializeField] private float chargeBeamLength = 14f;
    [Tooltip("The charged ray's width, by charge tier.")]
    [SerializeField] private float[] chargeBeamWidths = { 0.8f, 1.2f, 1.6f };
    [Tooltip("× base damage, by charge tier.")]
    [SerializeField] private float[] chargeBeamDamageMultipliers = { 1.5f, 2.5f, 3.5f };

    [Header("Archetype — Cluster bombs (Fire_Cluster)")]
    [Tooltip("Sparks each fireball splits into where it lands. Sparks never split again.")]
    [SerializeField] private int clusterSparks = 3;
    [Tooltip("Spark size as a fraction of a fireball.")]
    [SerializeField] private float clusterSparkScale = 0.6f;
    [SerializeField] private float clusterSparkDamageMultiplier = 0.25f;
    [Tooltip("How far out from the impact sparks start, so they clear the enemy that was just hit.")]
    [SerializeField] private float clusterSparkOffset = 0.9f;
    [Tooltip("Smaller blasts that chase each meteor, in a ring round where it landed.")]
    [SerializeField] private int clusterBlasts = 3;
    [SerializeField] private float clusterBlastDelay = 0.25f;
    [SerializeField] private float clusterBlastRingRadius = 1.4f;
    [SerializeField] private float clusterBlastRadius = 1f;
    [SerializeField] private float clusterBlastDamageMultiplier = 0.5f;
    [SerializeField] private float clusterBlastVisualScale = 0.6f;

    [Header("Augment — Scorch (Fire_Scorch)")]
    [Tooltip("Burning floor under a round hit: fireballs, sparks, meteors, blasts. A ScorchedGround circle, sized to the hit.")]
    [SerializeField] private GameObject scorchCirclePrefab;
    [Tooltip("Burning floor along a beam. A ScorchedGround box, sized to the beam.")]
    [SerializeField] private GameObject scorchStripPrefab;
    [Tooltip("Burning floor left by the sweep: a crescent over the sweep's hitbox. A ScorchedGround box, sized to that hitbox.")]
    [SerializeField] private GameObject scorchSweepPrefab;
    [Tooltip("Scorch radius where a fireball lands (it has no blast to size it). Sparks shrink it by their size.")]
    [SerializeField] private float fireballScorchRadius = 0.6f;

    [Header("Aim")]
    [Tooltip("How far the aim snaps onto an enemy. Fireballs home and their own seek radius is 9, so the pointer must not stop short of where the projectile will hunt.")]
    [SerializeField] private float autoAimRadius = 10f;

    [Header("Cleave")]
    [SerializeField] private GameObject cleaveEffectObject;
    [SerializeField] private float cleaveRadius = 2.5f;
    [SerializeField] private float cleaveDuration = 0.4f;
    [SerializeField] private int cleaveBurnDuration = 3;

    bool isCharging = false;
    float chargeDuration = 0f;

    // Whether Scorch was owned at the last attack. Meteors and fireballs land after the attack that sent
    // them, so their scorch reads this rather than an upgrade set they no longer have.
    bool scorching;

    // Cached so a burst doesn't allocate a delegate per fireball.
    System.Action<Vector2> splitIntoSparks;
    System.Action<Vector2> scorchUnderFireball;
    System.Action<Vector2> scorchUnderSpark;

    private void Awake()
    {
        splitIntoSparks = SplitIntoSparks;
        scorchUnderFireball = point => ScorchCircle(point, fireballScorchRadius);
        scorchUnderSpark = point => ScorchCircle(point, fireballScorchRadius * clusterSparkScale);
    }

    public bool IsCharging => isCharging;

    public float ChargeProgress =>
        isCharging && maxChargeTime > 0f ? Mathf.Clamp01(chargeDuration / maxChargeTime) : 0f;

    public bool IsMaxCharge =>
        isCharging && maxChargeTime > 0f && chargeDuration >= maxChargeTime;

    // No upgrade gate: the meteors are Fire's baseline charge.
    public bool CanShowChargeIndicator(HashSet<UpgradeType> upgrades, PlayerController player) =>
        player.IsMeleeReady;

    public void OnCharge(Transform player, HashSet<UpgradeType> upgrades, bool cancel = false)
    {
        if (cancel)
        {
            ResetCharge();
            return;
        }

        isCharging = true;
        chargeDuration = 0;
    }

    private IEnumerator Swing(Transform player)
    {
        float reach = MeleeAugmentUtility.ScaleDistance(distanceFromPlayer);
        float duration = MeleeAugmentUtility.ScaleSwingDuration(swingDuration);
        Vector3 spawnPos = player.position + player.up * reach;

        GameObject weaponHitbox = PrefabPool.Instance!.Spawn(weaponCollider, spawnPos, Quaternion.identity);
        weaponHitbox.transform.up = player.up;
        MeleeAugmentUtility.ApplyRangeScale(weaponHitbox.transform);
        ScorchUnderSweep(weaponHitbox);

        GameObject effect = null;
        if (weakEffectObject != null)
        {
            effect = PrefabPool.Instance!.Spawn(weakEffectObject, spawnPos, Quaternion.identity, player);
            effect.transform.up = player.up;
            MeleeAugmentUtility.ApplyRangeScale(effect.transform);
            effect.GetComponent<IAttackAnimator>()?.PlayAnimation();
        }

        AudioSystem.Play(AudioSystem.Sound.Slash_FireBasic);

        yield return new WaitForSeconds(duration);

        PrefabPool.Instance!.Release(weaponHitbox);
        if (effect != null)
        {
            PrefabPool.Instance!.Release(effect);
        }
    }

    public float OnTap(Transform player, HashSet<UpgradeType> upgrades)
    {
        // A charge release arrives here too (ReleaseChargeAttack dispatches to OnTap); isCharging tells
        // them apart.
        bool beams = upgrades.Contains(UpgradeType.Fire_Beams);
        bool burn = upgrades.Contains(UpgradeType.Fire_RangedBurn);
        scorching = upgrades.Contains(UpgradeType.Fire_Scorch);

        if (isCharging)
        {
            int tier = ChargeTier();
            ResetCharge();
            if (beams)
            {
                FireBeam(player, chargeBeamLength, PerTier(chargeBeamWidths, tier, 1f), PerTier(chargeBeamDamageMultipliers, tier, 2f), burn);
                AudioSystem.Play(AudioSystem.Sound.Slash_FireEruption);
            }
            else
            {
                CallMeteors(player, upgrades, tier);
            }

            return chargeCooldown;
        }

        transform.position = MeleeAugmentUtility.ForwardOffset(player, distanceFromPlayer);
        transform.up = player.up;
        StartCoroutine(Swing(player));
        if (beams)
        {
            FireBeam(player, tapBeamLength, tapBeamWidth, tapBeamDamageMultiplier, burn);
        }
        else
        {
            StartCoroutine(FireballBurst(player, upgrades.Contains(UpgradeType.Fire_Cluster)));
        }

        return meleeCooldown;
    }

    private static float PerTier(float[] values, int tier, float fallback) =>
        values.Length > 0 ? values[Mathf.Min(tier, values.Length - 1)] : fallback;

    /// <summary>
    /// Beams: an instant ray along the facing. Applies Burn with Sear, which otherwise only rides on the
    /// meteors this archetype replaces.
    /// </summary>
    private void FireBeam(Transform player, float length, float width, float damageMultiplier, bool burn)
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        float damage = GameManager.Instance.GetEffectiveBaseDamage() * damageMultiplier;
        Vector2 origin = player.position + player.up * beamOriginOffset;
        float reached = BeamStrike.Fire(origin, player.up, length, width, beamPrefab, beamLifetime, enemy =>
        {
            enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Fire, damage),
                new MoveType(Element.Fire, AttackKind.Ranged));
            if (burn)
            {
                GameManager.Instance.AddEffect(enemy, GameManager.EnemyEffect.Burn, meteorBurnTicks);
            }
        });

        Scorch(scorchStripPrefab, origin, player.up, new Vector2(width, reached));
    }

    // ---- Scorch ----

    /// <summary>
    /// Lays a burning patch whose unit shape is stretched to <paramref name="size"/>: its width, and its
    /// length along <paramref name="up"/>. Does nothing without Scorch.
    /// </summary>
    private void Scorch(GameObject prefab, Vector2 origin, Vector2 up, Vector2 size)
    {
        if (!scorching || prefab == null || PrefabPool.Instance == null)
        {
            return;
        }

        GameObject patch = PrefabPool.Instance.Spawn(prefab, origin, Quaternion.identity);
        patch.transform.up = up;
        patch.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    /// <summary>A round patch, turned at random so neighbouring scorch marks don't look stamped.</summary>
    private void ScorchCircle(Vector2 centre, float radius) =>
        Scorch(scorchCirclePrefab, centre, Quaternion.Euler(0f, 0f, Random.value * 360f) * Vector2.up,
            Vector2.one * (radius * 2f));

    /// <summary>A crescent over the sweep's own hitbox, so range upgrades widen the scorch too.</summary>
    private void ScorchUnderSweep(GameObject hitbox)
    {
        if (!scorching || !hitbox.TryGetComponent(out BoxCollider2D box))
        {
            return;
        }

        Vector2 baseCentre = hitbox.transform.TransformPoint(box.offset - new Vector2(0f, box.size.y * 0.5f));
        Vector2 size = Vector2.Scale(box.size, hitbox.transform.lossyScale);
        Scorch(scorchSweepPrefab, baseCentre, hitbox.transform.up, size);
    }

    /// <summary>0 under half a charge, 1 from half, 2 at full.</summary>
    private int ChargeTier()
    {
        float progress = maxChargeTime > 0f ? Mathf.Clamp01(chargeDuration / maxChargeTime) : 1f;
        return Mathf.Clamp((int)(progress * 2f), 0, 2);
    }

    // ---- Charge: meteors ----

    private void CallMeteors(Transform player, HashSet<UpgradeType> upgrades, int tier)
    {
        int count = meteorsPerTier.Length > 0 ? meteorsPerTier[Mathf.Min(tier, meteorsPerTier.Length - 1)] : 1;

        // Onto the nearest enemy the aim would snap to, else straight ahead.
        Vector2 target = ActiveEnemyRegistry.TryGetNearest(player.position, autoAimRadius, out EnemyController nearest, out _)
            ? (Vector2)nearest.transform.position
            : (Vector2)player.position + (Vector2)player.up * meteorFallbackDistance;

        StartCoroutine(MeteorShower(target, count, upgrades.Contains(UpgradeType.Fire_RangedBurn), upgrades.Contains(UpgradeType.Fire_Cluster)));
    }

    private IEnumerator MeteorShower(Vector2 target, int count, bool burn, bool cluster)
    {
        for (int i = 0; i < count; i++)
        {
            // The first lands dead on the target; the rest scatter round it.
            Vector2 landing = i == 0 ? target : target + Random.insideUnitCircle * meteorScatterRadius;
            StartCoroutine(Meteor(landing, burn, cluster));

            if (i < count - 1)
            {
                yield return new WaitForSeconds(meteorInterval);
            }
        }
    }

    private IEnumerator Meteor(Vector2 landing, bool burn, bool cluster)
    {
        if (meteorPrefab != null)
        {
            GameObject meteor = PrefabPool.Instance!.Spawn(meteorPrefab, landing, Quaternion.identity);
            meteor.GetComponent<PooledInstance>()?.ReleaseAfter(meteorLifetime);
        }

        yield return new WaitForSeconds(meteorFallTime);

        Blast(landing, meteorRadius, meteorDamageMultiplier, burn, 1f);

        if (!cluster || clusterBlasts <= 0)
        {
            yield break;
        }

        // Cluster: a ring of smaller blasts chases the meteor, starting at a random angle so a shower's
        // rings don't all line up.
        yield return new WaitForSeconds(clusterBlastDelay);
        float start = Random.value * 360f;
        for (int i = 0; i < clusterBlasts; i++)
        {
            Vector2 offset = Quaternion.Euler(0f, 0f, start + i * 360f / clusterBlasts) * Vector2.up * clusterBlastRingRadius;
            Blast(landing + offset, clusterBlastRadius, clusterBlastDamageMultiplier, burn, clusterBlastVisualScale);
        }
    }

    /// <summary>Damages every enemy around <paramref name="point"/> and plays the impact there.</summary>
    private void Blast(Vector2 point, float radius, float damageMultiplier, bool burn, float visualScale)
    {
        if (meteorImpactPrefab != null)
        {
            GameObject impact = PrefabPool.Instance!.Spawn(meteorImpactPrefab, point, Quaternion.identity);
            impact.transform.localScale = Vector3.one * visualScale;
            foreach (ParticleSystem ps in impact.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Play(true);
            }

            impact.GetComponent<PooledInstance>()?.ReleaseWhenParticlesDone();
        }

        AudioSystem.Play(AudioSystem.Sound.Slash_FireEruption);

        if (GameManager.Instance == null)
        {
            return;
        }

        float damage = GameManager.Instance.GetEffectiveBaseDamage() * GameManager.Instance.GetEffectiveRangedMultiplier() * damageMultiplier;
        MeleeAugmentUtility.DamageEnemiesInRadius(point, radius, enemy =>
        {
            enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Fire, damage),
                new MoveType(Element.Fire, AttackKind.Ranged));
            if (burn)
            {
                GameManager.Instance.AddEffect(enemy, GameManager.EnemyEffect.Burn, meteorBurnTicks);
            }
        });

        ScorchCircle(point, radius);
    }

    // ---- Tap: fireballs ----

    /// <summary>
    /// The spellblade's real payload: a short burst of homing fireballs fanned around the player's facing.
    /// Direction is snapshotted per-shot so the burst tracks the player if they turn mid-burst.
    /// </summary>
    private IEnumerator FireballBurst(Transform player, bool cluster)
    {
        if (fireballPrefab == null || fireballsPerBurst <= 0)
        {
            yield break;
        }

        float step = fireballsPerBurst > 1 ? fireballSpreadAngle / (fireballsPerBurst - 1) : 0f;
        float startAngle = -fireballSpreadAngle * 0.5f;

        for (int i = 0; i < fireballsPerBurst; i++)
        {
            if (player == null)
            {
                yield break;
            }

            float angle = fireballsPerBurst > 1 ? startAngle + step * i : 0f;
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * player.up;
            LaunchFireball(player.position + (Vector3)(direction.normalized * fireballSpawnOffset), direction,
                fireballDamageMultiplier, 1f, cluster ? splitIntoSparks : scorchUnderFireball);

            if (fireballInterval > 0f)
            {
                yield return new WaitForSeconds(fireballInterval);
            }
        }
    }

    private void LaunchFireball(Vector3 spawnPos, Vector2 direction, float damageMultiplier, float scale, System.Action<Vector2> onImpact)
    {
        GameObject obj = PrefabPool.Instance!.Spawn(fireballPrefab, spawnPos, Quaternion.identity);
        PlayerProjectile projectile = obj.GetComponent<PlayerProjectile>();
        if (projectile == null)
        {
            PrefabPool.Instance!.Release(obj);
            return;
        }

        // Set every time: the pool hands sparks and fireballs out of the same stock.
        obj.transform.localScale = fireballPrefab.transform.localScale * scale;

        float damage = GameManager.Instance.GetEffectiveBaseDamage() * damageMultiplier;
        projectile.Launch(Element.Fire, damage, direction, fireballSpeed);
        projectile.EnableHoming(fireballHomingTurnRate);
        projectile.SetOnImpact(onImpact);
    }

    /// <summary>Cluster: a fireball's impact bursts into small homing sparks, fanned evenly outward.</summary>
    private void SplitIntoSparks(Vector2 point)
    {
        scorchUnderFireball(point);
        if (fireballPrefab == null || GameManager.Instance == null)
        {
            return;
        }

        float start = Random.value * 360f;
        for (int i = 0; i < clusterSparks; i++)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, start + i * 360f / clusterSparks) * Vector2.up;
            LaunchFireball(point + direction * clusterSparkOffset, direction, clusterSparkDamageMultiplier, clusterSparkScale, scorchUnderSpark);
        }
    }

    private void ResetCharge()
    {
        isCharging = false;
        chargeDuration = 0;
    }

    private void Update()
    {
        if (isCharging && chargeDuration < maxChargeTime)
        {
            chargeDuration = Mathf.Min(chargeDuration + Time.deltaTime, maxChargeTime);
        }
    }

    public void OnBuffEnd(Transform player, SwordProjectile sword, HashSet<UpgradeType> upgrades)
    {
        ResetCharge();
        sword.sprite.transform.localEulerAngles = Vector3.zero;
        sword.ToggleSwingTrail(false);
    }

    public void OnBuffStart(Transform player, SwordProjectile sword, HashSet<UpgradeType> upgrades)
    {
        sword.ToggleSwingTrail(true);
    }

    public void Cleave(Transform player, HashSet<UpgradeType> upgrades)
    {
        StartCoroutine(PlayCleave(player, upgrades));
    }

    private IEnumerator PlayCleave(Transform player, HashSet<UpgradeType> upgrades)
    {
        bool applyCleaveBurn = upgrades.Contains(UpgradeType.Fire_RangedBurn);
        MeleeAugmentUtility.DamageEnemiesInRadius(player.position, MeleeAugmentUtility.ScaleSeekRadius(cleaveRadius), enemy =>
        {
            enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Fire, GameManager.Instance.GetEffectiveBaseDamage()),
                new MoveType(Element.Fire, AttackKind.MeleeStrike));
            if (applyCleaveBurn)
            {
                GameManager.Instance.AddEffect(enemy, GameManager.EnemyEffect.Burn, cleaveBurnDuration);
            }
        });

        AudioSystem.Play(AudioSystem.Sound.Slash_FireBasic);

        if (cleaveEffectObject == null)
        {
            yield break;
        }

        GameObject effect = PrefabPool.Instance!.Spawn(cleaveEffectObject, player.position, Quaternion.identity, player);
        effect.transform.up = player.up;
        IAttackAnimator attackAnimator = effect.GetComponent<IAttackAnimator>();
        attackAnimator.PlayAnimation();

        yield return new WaitForSeconds(MeleeAugmentUtility.ScaleSwingDuration(cleaveDuration));

        PrefabPool.Instance!.Release(effect);
    }

    public void OnMeleeHit(Transform player, EnemyController enemy, HashSet<UpgradeType> upgrades)
    {
        float damage = GameManager.Instance.GetEffectiveBaseDamage() * meleeDamageMultiplier;
        enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Fire, damage),
            new MoveType(Element.Fire, AttackKind.MeleeStrike));
    }

    public void OnRangedFlight(Transform player, SwordProjectile sword, HashSet<UpgradeType> upgrades)
    {
        // Blade colour + trail are driven centrally in SwordProjectile.UpdateFlightVisuals now; nothing
        // element-specific happens on Fire's flight anymore.
    }

    public void OnRangedHit(Transform player, SwordProjectile sword, Transform hitSource, EnemyController enemy, HashSet<UpgradeType> upgrades)
    {
        enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Fire, GameManager.Instance.GetEffectiveBaseDamage() * GameManager.Instance.GetEffectiveRangedMultiplier()),
            new MoveType(Element.Fire, AttackKind.Ranged));
        if (upgrades.Contains(UpgradeType.Fire_RangedBurn))
        {
            GameManager.Instance.AddEffect(enemy, GameManager.EnemyEffect.Burn, 3);
        }
    }

    public float AutoAimRadius => autoAimRadius;
}
