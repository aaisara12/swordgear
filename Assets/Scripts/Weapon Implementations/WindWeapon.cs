using System.Collections.Generic;
using System.Collections;
using UnityEngine;

/// <summary>
/// Wind is the fan. Its defining trick is defensive: enemy projectiles caught inside the fan while it is
/// swinging are batted away and reborn as wind darts flying along the direction the player swung. The
/// reflect window is the swing plus a short grace period — long enough to forgive late input, short enough
/// that it still reads as a parry rather than a passive aura.
/// <para>
/// The charge throws the fan like a boomerang: out along the facing, back to the player, cutting what it
/// passes both ways and turning shots it touches into darts. The player is fanless until it's back.
/// </para>
/// </summary>
public class WindWeapon : MonoBehaviour, IElementalWeapon, IMeleeChargeProvider
{
    [Header("Hitbox Spawning")]
    [SerializeField] private GameObject weaponCollider;
    [SerializeField] private float swingDuration = 0.5f;
    [SerializeField] private float distanceFromPlayer = 0.5f;
    [SerializeField] private string animName;
    [SerializeField] private GameObject effectObject;
    [Header("Combat")]
    [SerializeField] private float attackRadius = ActiveEnemyRegistry.AutoTargetRadius;
    [SerializeField] private float dashFactor = 0.2f;
    [SerializeField] private float meleeCooldown = 0.3f;

    [Header("Aim")]
    [Tooltip("How far the aim snaps onto an enemy. Melee reach; the darts fly straight, so pointing them stays the player's job.")]
    [SerializeField] private float autoAimRadius = 5f;

    [Header("Cleave")]
    [SerializeField] private GameObject cleaveEffectObject;
    [SerializeField] private float cleaveRadius = 2.5f;
    [SerializeField] private float cleaveDuration = 0.4f;

    [Header("Fan Reflect")]
    [SerializeField] private GameObject windDartPrefab;
    [Tooltip("Radius around the fan hitbox that catches enemy projectiles while the swing is live.")]
    [SerializeField] private float reflectRadius = 2.2f;
    [Tooltip("Extra seconds after the swing's hitbox ends during which the fan still deflects. Input leniency, so the parry isn't frame-tight.")]
    [SerializeField] private float reflectGraceDuration = 0.18f;
    [SerializeField] private LayerMask reflectLayers = 1 << 9; // Projectiles
    [SerializeField] private float dartSpeed = 13f;
    [SerializeField] private float dartDamageMultiplier = 0.9f;
    [Tooltip("Total cone the darts fan out over, centred on the direction the player swung.")]
    [SerializeField] private float dartSpreadAngle = 40f;
    [SerializeField] private float dartSpreadStep = 12f;
    [SerializeField] private float dartSpawnOffset = 0.4f;

    [Header("Charge — boomerang fan")]
    [Tooltip("The thrown fan: a melee PlayerHitbox with its spin authored in its own clip. Moved here, not by itself.")]
    [SerializeField] private GameObject boomerangPrefab;
    [Tooltip("Seconds of hold for the longest throw.")]
    [SerializeField] private float maxChargeTime = 0.7f;
    [Tooltip("How far the fan flies out with almost no charge, and at full charge.")]
    [SerializeField] private float boomerangMinDistance = 4f;
    [SerializeField] private float boomerangMaxDistance = 8f;
    [SerializeField] private float boomerangSpeed = 14f;
    [Tooltip("× base damage per pass: an enemy is cut once going out and once coming back.")]
    [SerializeField] private float boomerangDamageMultiplier = 0.8f;
    [Tooltip("Radius round the fan that turns enemy shots into darts as it flies.")]
    [SerializeField] private float boomerangReflectRadius = 1.2f;
    [Tooltip("How close to the player the fan has to get to count as caught.")]
    [SerializeField] private float boomerangCatchDistance = 0.8f;
    [Tooltip("Backstop on the return leg, in case the fan can't reach the player.")]
    [SerializeField] private float boomerangMaxReturnSeconds = 3f;
    [SerializeField] private LayerMask boomerangBlockers = 1 << 7;

    [Header("Archetype — Enlarge (Wind_Enlarge)")]
    [SerializeField] private float enlargeDamageMultiplier = 0.6f;
    [Tooltip("Size of the swing — hitbox, effect and parry circle — as a multiple of the plain fan's.")]
    [SerializeField] private float enlargeSwingScale = 2f;
    [SerializeField] private float enlargeBoomerangScale = 1.8f;
    [SerializeField] private float enlargeBoomerangDistance = 1.5f;

    [Header("Archetype — Absorb (Wind_Absorb)")]
    [Tooltip("Seconds each blocked shot empowers the fan for.")]
    [SerializeField] private float absorbEmpowerSeconds = 4f;
    [Tooltip("While empowered, every enemy the fan hits is cut again by a wind blade this long after.")]
    [SerializeField] private float echoDelay = 0.15f;
    [Tooltip("× base damage of each echo.")]
    [SerializeField] private float echoDamageMultiplier = 0.6f;
    [Tooltip("The echo's look: a ghostly variant of the slash effect, played on the enemy.")]
    [SerializeField] private GameObject echoEffectPrefab;
    [SerializeField] private float echoEffectLifetime = 0.4f;
    [SerializeField] private string echoLabel = "ECHO";

    [Header("Wind Charges")]
    [SerializeField] private int maxWindCharges = 5;

    [Header("Ranged - Wisp Empower (partial charges)")]
    [SerializeField] private GameObject wispEffectPrefab;
    [SerializeField] private float wispBaseRadius = 1.5f;
    [SerializeField] private float wispRadiusPerCharge = 0.4f;
    [SerializeField] private float wispBaseDamageMultiplier = 0.3f;
    [SerializeField] private float wispDamageMultiplierPerCharge = 0.15f;
    [SerializeField] private float wispTickInterval = 0.4f;
    [SerializeField] private float wispBaseDuration = 1.5f;
    [SerializeField] private float wispDurationPerCharge = 0.5f;

    [Header("Ranged - Tornado Empower (max charges)")]
    [SerializeField] private GameObject tornadoEffectPrefab;
    [SerializeField] private float tornadoRadius = 4f;
    [SerializeField] private float tornadoDamageMultiplier = 1.2f;
    [SerializeField] private float tornadoTickInterval = 0.35f;
    [SerializeField] private float tornadoDuration = 4f;
    [SerializeField] private float tornadoPullForce = 4.5f;

    [Header("Rending Gale (Buffetted debuff)")]
    [SerializeField] private int buffettedDuration = 3;

    private int windCharges = 0;
    private int _lastFlightFrame = -1;

    private bool isCharging;
    private float chargeDuration;

    // The fan in flight: while it's out, the player has nothing to swing or throw.
    private GameObject thrownFan;
    private Coroutine boomerangRoutine;
    private PlayerController fanThrower;
    private bool FanOut => thrownFan != null;

    // Absorb: until when blocked shots keep the fan empowered (echoing its hits).
    private float empoweredUntil;
    private bool Empowered => Time.time < empoweredUntil;

    // Over the player while the echo is live — Absorb's only state worth a callout.
    public string ChargePhaseLabel => Empowered ? echoLabel : string.Empty;

    // ---- IMeleeChargeProvider ----

    public bool IsCharging => isCharging;

    public float ChargeProgress =>
        isCharging && maxChargeTime > 0f ? Mathf.Clamp01(chargeDuration / maxChargeTime) : 0f;

    public bool IsMaxCharge =>
        isCharging && maxChargeTime > 0f && chargeDuration >= maxChargeTime;

    // No upgrade gate: the boomerang is Wind's baseline charge. Nothing to show while the fan is away.
    public bool CanShowChargeIndicator(HashSet<UpgradeType> upgrades, PlayerController player) =>
        player.IsMeleeReady && !FanOut;

    public void OnCharge(Transform player, HashSet<UpgradeType> upgrades, bool cancel = false)
    {
        if (cancel || FanOut)
        {
            ResetCharge();
            return;
        }

        if (isCharging)
        {
            return;
        }

        isCharging = true;
        chargeDuration = 0f;
    }

    private void Update()
    {
        if (isCharging && chargeDuration < maxChargeTime)
        {
            chargeDuration = Mathf.Min(chargeDuration + Time.deltaTime, maxChargeTime);
        }
    }

    private void ResetCharge()
    {
        isCharging = false;
        chargeDuration = 0f;
    }

    /// <summary>
    /// The boomerang: out along the facing (stopping short of walls), then back to the player. The collider
    /// is toggled at the turn so every enemy gets cut once on each leg.
    /// </summary>
    private IEnumerator ThrowFan(Transform player, float charge, bool enlarge, bool absorb)
    {
        Vector2 direction = ((Vector2)player.up).sqrMagnitude > 0.001f ? ((Vector2)player.up).normalized : Vector2.up;
        float distance = MeleeAugmentUtility.ScaleDistance(Mathf.Lerp(boomerangMinDistance, boomerangMaxDistance, charge))
                         * (enlarge ? enlargeBoomerangDistance : 1f);
        float size = enlarge ? enlargeBoomerangScale : 1f;
        float reflectRadiusHere = boomerangReflectRadius * size;
        Vector2 start = player.position;
        Vector2 turnPoint = MeleeAugmentUtility.ClampToWall(start, direction, distance, boomerangBlockers, 0.5f);

        thrownFan = PrefabPool.Instance!.Spawn(boomerangPrefab, start, Quaternion.identity);
        thrownFan.transform.localScale *= size;
        MeleeAugmentUtility.ApplyRangeScale(thrownFan.transform);
        Collider2D fanCollider = thrownFan.GetComponent<Collider2D>();
        fanThrower = player.GetComponent<PlayerController>();
        fanThrower?.SetWeaponVisible(false);
        AudioSystem.Play(AudioSystem.Sound.Slash_Basic);

        int reflected = 0;

        // Out.
        while (thrownFan != null && Vector2.Distance(thrownFan.transform.position, turnPoint) > 0.05f)
        {
            thrownFan.transform.position = Vector2.MoveTowards(thrownFan.transform.position, turnPoint, boomerangSpeed * Time.deltaTime);
            reflected += ReflectProjectiles(thrownFan.transform.position, direction, reflected, reflectRadiusHere, absorb);
            yield return null;
        }

        // Turn: re-arm the hitbox so the way back cuts again.
        if (fanCollider != null)
        {
            fanCollider.enabled = false;
            yield return new WaitForFixedUpdate();
            fanCollider.enabled = true;
        }

        // Back.
        float returning = 0f;
        while (thrownFan != null && player != null && returning < boomerangMaxReturnSeconds
               && Vector2.Distance(thrownFan.transform.position, player.position) > boomerangCatchDistance)
        {
            Vector2 back = ((Vector2)player.position - (Vector2)thrownFan.transform.position).normalized;
            thrownFan.transform.position = Vector2.MoveTowards(thrownFan.transform.position, player.position, boomerangSpeed * Time.deltaTime);
            reflected += ReflectProjectiles(thrownFan.transform.position, back, reflected, reflectRadiusHere, absorb);
            returning += Time.deltaTime;
            yield return null;
        }

        CatchFan();
    }

    /// <summary>Returns the fan to the player's hand, from wherever it is.</summary>
    private void CatchFan()
    {
        if (thrownFan != null)
        {
            PrefabPool.Instance!.Release(thrownFan);
        }

        thrownFan = null;
        boomerangRoutine = null;
        fanThrower?.SetWeaponVisible(true);
        fanThrower = null;
    }

    /// <summary>
    /// One swing. <paramref name="scale"/> grows the hitbox, effect and parry circle (Enlarge);
    /// <paramref name="absorb"/> blocks shots instead of reflecting them (Absorb).
    /// </summary>
    private IEnumerator Swing(Transform player, float scale, bool absorb)
    {
        float reach = MeleeAugmentUtility.ScaleDistance(distanceFromPlayer) * scale;
        float duration = MeleeAugmentUtility.ScaleSwingDuration(swingDuration);
        Vector3 spawnPos = player.position + player.up * reach;

        GameObject weaponHitbox = PrefabPool.Instance!.Spawn(weaponCollider, spawnPos, Quaternion.identity);
        Animator anim = weaponHitbox.GetComponentInChildren<Animator>();
        weaponHitbox.transform.up = player.up;
        weaponHitbox.transform.localScale *= scale;
        MeleeAugmentUtility.ApplyRangeScale(weaponHitbox.transform);

        float elapsedTime = 0f;

        GameObject effect = null;
        if (effectObject != null)
        {
            effect = PrefabPool.Instance!.Spawn(effectObject, spawnPos, Quaternion.identity, player);
            effect.transform.up = player.up;
            effect.transform.localScale *= scale;
            MeleeAugmentUtility.ApplyRangeScale(effect.transform);
            IAttackAnimator attackAnimator = effect.GetComponent<IAttackAnimator>();
            attackAnimator.PlayAnimation();
            AudioSystem.Play(AudioSystem.Sound.Slash_Basic);
        }
        else
        {
            anim.Play(animName);
        }

        // Snapshot the swing direction: the darts fly where the fan was aimed, even if the player turns
        // while the swing is still resolving.
        Vector2 swingFacing = player.up;
        int reflectedThisSwing = 0;

        // The reflect window outlives the damage hitbox by a flat grace period, so a shot that arrives a
        // few frames late still gets batted away. Deliberately NOT scaled by attack speed: this is input
        // leniency, and it shouldn't shrink just because the player stacked haste.
        float reflectWindow = duration + Mathf.Max(0f, reflectGraceDuration);
        bool swingVisualsReleased = false;

        while (elapsedTime < reflectWindow)
        {
            // Recomputed rather than read off the hitbox: the hitbox is gone during the grace window, and
            // anchoring to the player keeps the fan held out in front of them if they walk after swinging.
            Vector2 reflectCenter = (Vector2)player.position + swingFacing * reach;
            reflectedThisSwing += ReflectProjectiles(reflectCenter, swingFacing, reflectedThisSwing, reflectRadius * scale, absorb);

            elapsedTime += Time.deltaTime;

            // Damage hitbox and VFX still end on the swing's own schedule; only the parry lingers.
            if (!swingVisualsReleased && elapsedTime >= duration)
            {
                ReleaseSwingVisuals(weaponHitbox, effect);
                swingVisualsReleased = true;
            }

            yield return null;
        }

        if (!swingVisualsReleased)
        {
            ReleaseSwingVisuals(weaponHitbox, effect);
        }
    }

    private static void ReleaseSwingVisuals(GameObject weaponHitbox, GameObject effect)
    {
        PrefabPool.Instance!.Release(weaponHitbox);
        if (effect != null)
        {
            PrefabPool.Instance!.Release(effect);
        }
    }

    private readonly Collider2D[] _reflectScanBuffer = new Collider2D[16];

    /// <summary>
    /// Consumes every enemy projectile inside the fan and replaces each with a wind dart launched along the
    /// swing direction. Returns how many were reflected so the caller can keep fanning subsequent darts out.
    /// With <paramref name="absorb"/> the shots are only blocked — no darts — and each block empowers the fan.
    /// </summary>
    private int ReflectProjectiles(Vector2 center, Vector2 facing, int alreadyReflected, float radius, bool absorb)
    {
        if (windDartPrefab == null && !absorb)
        {
            return 0;
        }

        int count = Physics2D.OverlapCircleNonAlloc(center, radius, _reflectScanBuffer, reflectLayers);
        int reflected = 0;

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = _reflectScanBuffer[i];
            if (hit == null) continue;

            EnemyProjectile incoming = hit.GetComponentInParent<EnemyProjectile>();
            if (incoming == null) continue;

            if (absorb)
            {
                empoweredUntil = Time.time + absorbEmpowerSeconds;
            }
            else
            {
                SpawnWindDart(incoming.transform.position, facing, alreadyReflected + reflected);
            }

            PrefabPool.Instance!.Release(incoming.gameObject);
            reflected++;
        }

        if (reflected > 0)
        {
            AudioSystem.Play(AudioSystem.Sound.Bounce);
        }

        return reflected;
    }

    private void SpawnWindDart(Vector2 origin, Vector2 facing, int dartIndex)
    {
        float angle = SpreadAngleForIndex(dartIndex, dartSpreadStep, dartSpreadAngle * 0.5f);
        Vector2 direction = ((Vector2)(Quaternion.Euler(0f, 0f, angle) * facing)).normalized;
        Vector3 spawnPos = (Vector3)(origin + direction * dartSpawnOffset);

        GameObject obj = PrefabPool.Instance!.Spawn(windDartPrefab, spawnPos, Quaternion.identity);
        PlayerProjectile dart = obj.GetComponent<PlayerProjectile>();
        if (dart == null)
        {
            PrefabPool.Instance!.Release(obj);
            return;
        }

        float damage = GameManager.Instance.GetEffectiveBaseDamage() * dartDamageMultiplier;
        dart.Launch(Element.Wind, damage, direction, dartSpeed);
    }

    /// <summary>
    /// Fans successive darts out from the centre line: 0, -step, +step, -2*step, +2*step, ... so a single
    /// reflect flies straight ahead and a caught volley spreads symmetrically.
    /// </summary>
    private static float SpreadAngleForIndex(int index, float step, float maxHalfAngle)
    {
        int rank = (index + 1) / 2;
        float sign = index % 2 == 0 ? 1f : -1f;
        return Mathf.Clamp(rank * step * sign, -maxHalfAngle, maxHalfAngle);
    }

    public void Strike(Transform player, HashSet<UpgradeType> upgrades)
    {
        bool enlarge = upgrades.Contains(UpgradeType.Wind_Enlarge);
        StartCoroutine(Swing(player, enlarge ? enlargeSwingScale : 1f, Absorbs(upgrades)));
    }

    // Enlarge wins if both archetypes are somehow owned.
    private static bool Absorbs(HashSet<UpgradeType> upgrades) =>
        upgrades.Contains(UpgradeType.Wind_Absorb) && !upgrades.Contains(UpgradeType.Wind_Enlarge);

    /// <summary>Absorb's echo: a wind blade cuts the enemy again a beat after the fan did.</summary>
    private IEnumerator Echo(EnemyController enemy)
    {
        yield return new WaitForSeconds(echoDelay);

        if (enemy == null || !enemy.gameObject.activeInHierarchy || GameManager.Instance == null)
        {
            yield break;
        }

        if (echoEffectPrefab != null)
        {
            GameObject effect = PrefabPool.Instance!.Spawn(echoEffectPrefab, enemy.transform.position, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            effect.GetComponent<IAttackAnimator>()?.PlayAnimation();
            effect.GetComponent<PooledInstance>()?.ReleaseAfter(echoEffectLifetime);
        }

        // Straight to the enemy, not back through OnMeleeHit, so an echo never echoes.
        enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Wind, GameManager.Instance.GetEffectiveBaseDamage() * echoDamageMultiplier),
            new MoveType(Element.Wind, AttackKind.MeleeStrike));
    }

    public float OnTap(Transform player, HashSet<UpgradeType> upgrades)
    {
        // The fan is in the air: nothing to swing until it's caught.
        if (FanOut)
        {
            ResetCharge();
            return 0f;
        }

        // A charge release arrives here too (ReleaseChargeAttack dispatches to OnTap); isCharging tells
        // them apart.
        if (isCharging)
        {
            float charge = ChargeProgress;
            ResetCharge();
            if (boomerangPrefab != null)
            {
                boomerangRoutine = StartCoroutine(ThrowFan(player, charge, upgrades.Contains(UpgradeType.Wind_Enlarge), Absorbs(upgrades)));
            }

            return meleeCooldown;
        }

        float seekRadius = MeleeAugmentUtility.ScaleSeekRadius(attackRadius);
        if (!ActiveEnemyRegistry.TryGetNearest(player.position, seekRadius, out EnemyController nearestEnemy, out float shortestDistance))
        {
            Strike(player, upgrades);
            return meleeCooldown;
        }

        Vector2 direction = ((Vector2)nearestEnemy.transform.position - (Vector2)player.position).normalized;
        player.up = direction;

        Vector2 dashPosition = (Vector2)player.position + direction * (shortestDistance * dashFactor);
        player.position = dashPosition;
        Strike(player, upgrades);
        return meleeCooldown;
    }

    public void OnBuffEnd(Transform player, SwordProjectile sword, HashSet<UpgradeType> upgrades)
    {
        windCharges = 0;
        empoweredUntil = 0f;
        ResetCharge();

        // Switching away snaps the fan back rather than leaving it hanging in the air.
        if (boomerangRoutine != null)
        {
            StopCoroutine(boomerangRoutine);
        }

        CatchFan();
    }

    public void OnBuffStart(Transform player, SwordProjectile sword, HashSet<UpgradeType> upgrades)
    {
        windCharges = 0;
    }

    public void Cleave(Transform player, HashSet<UpgradeType> upgrades)
    {
        StartCoroutine(PlayCleave(player));
    }

    private IEnumerator PlayCleave(Transform player)
    {
        MeleeAugmentUtility.DamageEnemiesInRadius(player.position, MeleeAugmentUtility.ScaleSeekRadius(cleaveRadius), enemy =>
        {
            enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Wind, GameManager.Instance.GetEffectiveBaseDamage()),
                new MoveType(Element.Wind, AttackKind.MeleeStrike));
        });

        AudioSystem.Play(AudioSystem.Sound.Slash_Basic);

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
        Testing.CinemachineTrackingTargetFromGameManagerSetter.Shake();

        // While the fan is out nothing else can be swinging, so its hits are the fan's.
        float multiplier = FanOut ? boomerangDamageMultiplier : 1f;
        if (upgrades.Contains(UpgradeType.Wind_Enlarge))
        {
            multiplier *= enlargeDamageMultiplier;
        }

        enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Wind, GameManager.Instance.GetEffectiveBaseDamage() * multiplier),
            new MoveType(Element.Wind, FanOut ? AttackKind.MeleeCharge : AttackKind.MeleeStrike));

        // One path for the swing and the thrown fan alike.
        if (Empowered && Absorbs(upgrades))
        {
            StartCoroutine(Echo(enemy));
        }

        if (upgrades.Contains(UpgradeType.Wind_Windstorm))
        {
            windCharges = Mathf.Min(windCharges + 1, maxWindCharges);
        }
    }

    public void OnRangedFlight(Transform player, SwordProjectile sword, HashSet<UpgradeType> upgrades)
    {
        // OnRangedFlight only fires on frames the sword is actually flying, so a gap in
        // Time.frameCount since the last call means a brand new throw just started.
        bool isNewThrow = Time.frameCount != _lastFlightFrame + 1;
        _lastFlightFrame = Time.frameCount;

        if (isNewThrow && upgrades.Contains(UpgradeType.Wind_Windstorm))
        {
            BeginEmpoweredThrow(sword);
        }

        sword.sprite.color = ElementVisuals.GetColor(Element.Wind);
    }

    private void BeginEmpoweredThrow(SwordProjectile sword)
    {
        int chargesUsed = windCharges;
        windCharges = 0;

        if (chargesUsed <= 0)
        {
            return;
        }

        if (chargesUsed >= maxWindCharges)
        {
            SpawnTornado(sword);
        }
        else
        {
            SpawnWisps(sword, chargesUsed);
        }
    }

    private void SpawnWisps(SwordProjectile sword, int chargesUsed)
    {
        if (wispEffectPrefab == null)
        {
            return;
        }

        // Spawned unparented (not under sword.transform): a Collider2D nested under the sword's
        // Rigidbody2D becomes part of its compound physics body, which was sticking the thrown
        // sword to terrain the wisp/tornado radius merely swept over. WindWispEffect instead
        // tracks the sword's position manually each frame.
        GameObject obj = PrefabPool.Instance!.Spawn(wispEffectPrefab, sword.transform.position, Quaternion.identity);
        WindWispEffect wisp = obj.GetComponent<WindWispEffect>();
        if (wisp == null)
        {
            return;
        }

        float radius = wispBaseRadius + wispRadiusPerCharge * chargesUsed;
        float damagePerTick = GameManager.Instance.GetEffectiveBaseDamage() * (wispBaseDamageMultiplier + wispDamageMultiplierPerCharge * chargesUsed);
        float duration = wispBaseDuration + wispDurationPerCharge * chargesUsed;

        wisp.Begin(sword.transform, radius, damagePerTick, wispTickInterval, duration);
    }

    private void SpawnTornado(SwordProjectile sword)
    {
        if (tornadoEffectPrefab == null)
        {
            return;
        }

        // Spawned unparented — see SpawnWisps for why this can't hang off sword.transform.
        GameObject obj = PrefabPool.Instance!.Spawn(tornadoEffectPrefab, sword.transform.position, Quaternion.identity);
        WindTornadoEffect tornado = obj.GetComponent<WindTornadoEffect>();
        if (tornado == null)
        {
            return;
        }

        float damagePerTick = GameManager.Instance.GetEffectiveBaseDamage() * tornadoDamageMultiplier;

        tornado.Begin(sword.transform, tornadoRadius, damagePerTick, tornadoTickInterval, tornadoDuration, tornadoPullForce);
    }

    public void OnRangedHit(Transform player, SwordProjectile sword, Transform hitSource, EnemyController enemy, HashSet<UpgradeType> upgrades)
    {
        enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Wind, GameManager.Instance.GetEffectiveBaseDamage() * GameManager.Instance.GetEffectiveRangedMultiplier()),
            new MoveType(Element.Wind, AttackKind.Ranged));

        if (upgrades.Contains(UpgradeType.Wind_RendingGale))
        {
            GameManager.Instance.AddEffect(enemy, GameManager.EnemyEffect.Buffetted, buffettedDuration);
        }
    }

    public float AutoAimRadius => autoAimRadius;
}
