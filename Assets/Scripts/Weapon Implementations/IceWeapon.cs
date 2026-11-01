using System.Collections.Generic;
using System.Collections;
using UnityEngine;

/// <summary>
/// Ice is the spear: a single committed thrust with long reach and heavy damage, paid for with a slow
/// attack rate. The hitbox is stretched along its local forward axis only — the spear pokes, it doesn't sweep.
/// The charge points the spear and rushes the player down the line behind it, hitting everything on the way.
/// </summary>
public class IceWeapon : MonoBehaviour, IElementalWeapon, IMeleeChargeProvider
{
    [Header("Hitbox Spawning")]
    [SerializeField] private GameObject weakCollider;  // the spear thrust hitbox
    [SerializeField] private float swingDuration = 0.5f;
    [SerializeField] private float distanceFromPlayer = 0.5f;
    [SerializeField] private string animName;
    [SerializeField] private GameObject effectObject;

    [Header("Spear")]
    [Tooltip("Stretches the thrust along its forward axis only, so reach grows without the hitbox widening.")]
    [SerializeField] private float reachScale = 1.9f;
    [Tooltip("The spear hits hard to pay for its slow cadence.")]
    [SerializeField] private float meleeDamageMultiplier = 1.8f;
    [Header("Ranged")]
    [SerializeField] private GameObject chillFieldObject;
    [SerializeField] private float fieldSpawnInterval = 0.2f;
    [SerializeField] private float fieldDuration = 3f;
    [Header("Combat")]
    [SerializeField] private float attackRadius = ActiveEnemyRegistry.AutoTargetRadius;
    [SerializeField] private float dashFactor = 0.2f;
    [SerializeField] private float meleeCooldown = 0.3f;
    [SerializeField] private int chillDuration = 5;

    [Header("Charge — spear rush")]
    [Tooltip("Seconds of hold for the longest rush.")]
    [SerializeField] private float maxChargeTime = 0.8f;
    [Tooltip("Rush length with almost no charge, and at full charge.")]
    [SerializeField] private float rushMinDistance = 2.5f;
    [SerializeField] private float rushMaxDistance = 6f;
    [SerializeField] private float rushDuration = 0.22f;
    [Tooltip("× base damage, to each enemy the spear runs through.")]
    [SerializeField] private float rushDamageMultiplier = 2.2f;
    [SerializeField] private float rushCooldown = 0.8f;
    [Tooltip("Layers the rush stops short of (the arena walls), so it can't carry the player into one.")]
    [SerializeField] private LayerMask rushBlockers = 1 << 7;
    [SerializeField] private float rushWallMargin = 0.5f;

    [Header("Archetype — Combo (Ice_Combo)")]
    [Tooltip("Tap reach as a fraction of the plain spear's.")]
    [SerializeField] private float comboReachMultiplier = 0.7f;
    [Tooltip("How much faster the tap swings and recovers.")]
    [SerializeField] private float comboSpeedMultiplier = 1.7f;
    [Tooltip("The charge becomes this many quick jabs instead of the rush.")]
    [SerializeField] private int comboJabs = 4;
    [SerializeField] private float comboJabInterval = 0.09f;
    [Tooltip("× base damage per jab.")]
    [SerializeField] private float comboJabDamageMultiplier = 0.9f;

    [Header("Archetype — Zone (Ice_Zone)")]
    [Tooltip("Tap reach as a multiple of the plain spear's.")]
    [SerializeField] private float zoneReachMultiplier = 1.4f;
    [Tooltip("How much wider the rush's hitbox is.")]
    [SerializeField] private float zoneRushWidthMultiplier = 2.2f;
    [Tooltip("How hard the rush shoves each enemy it hits along its line. An impulse inside the enemy's " +
             "short knockback window, so roughly force × 0.06 units of travel (measured): 60 throws it ~3.5 " +
             "on top of where the rush itself carries it.")]
    [SerializeField] private float zoneShoveForce = 60f;

    [Header("Aim")]
    [Tooltip("How far the aim snaps onto an enemy. Past the 4.5 attack radius, since the spear's reach scale carries it further than a bare swing.")]
    [SerializeField] private float autoAimRadius = 7f;

    [Header("Cleave")]
    [SerializeField] private GameObject cleaveEffectObject;
    [SerializeField] private float cleaveRadius = 2.5f;
    [SerializeField] private float cleaveDuration = 0.4f;

    private bool isCharging;
    private float chargeDuration;

    // While the rush runs, hits are rush hits, and their direction is the rush's (OnMeleeHit's player
    // argument is not the player).
    private bool rushing;
    private bool zoneRush;
    private Vector2 rushDirection;

    // Once per enemy per rush: a shoved enemy can drop out ahead of the moving hitbox and be run into again.
    private readonly HashSet<EnemyController> rushHits = new HashSet<EnemyController>();

    // Combo's jabs reuse the swing's hitbox; their hits are told apart by time.
    private float jabbingUntil;
    private bool Jabbing => Time.time < jabbingUntil;

    // ---- IMeleeChargeProvider ----

    public bool IsCharging => isCharging;

    public float ChargeProgress =>
        isCharging && maxChargeTime > 0f ? Mathf.Clamp01(chargeDuration / maxChargeTime) : 0f;

    public bool IsMaxCharge =>
        isCharging && maxChargeTime > 0f && chargeDuration >= maxChargeTime;

    // No upgrade gate: the rush is Ice's baseline charge.
    public bool CanShowChargeIndicator(HashSet<UpgradeType> upgrades, PlayerController player) =>
        player.IsMeleeReady;

    public void OnCharge(Transform player, HashSet<UpgradeType> upgrades, bool cancel = false)
    {
        if (cancel)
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

    public void OnBuffEnd(Transform player, SwordProjectile sword, HashSet<UpgradeType> upgrades)
    {
        ResetCharge();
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
    /// The rush: carries the player along their facing behind the stretched spear hitbox, with i-frames for
    /// the ride, stopping short of any wall in the way.
    /// </summary>
    private IEnumerator Rush(Transform player, float charge, bool zone)
    {
        float duration = MeleeAugmentUtility.ScaleSwingDuration(rushDuration);
        float distance = MeleeAugmentUtility.ScaleDistance(Mathf.Lerp(rushMinDistance, rushMaxDistance, charge));

        rushDirection = ((Vector2)player.up).sqrMagnitude > 0.001f ? ((Vector2)player.up).normalized : Vector2.up;
        Vector2 start = player.position;
        Vector2 destination = MeleeAugmentUtility.ClampToWall(start, rushDirection, distance, rushBlockers, rushWallMargin);

        player.GetComponent<PlayerController>()?.GrantIFrames(duration);

        float reach = MeleeAugmentUtility.ScaleDistance(distanceFromPlayer);
        GameObject hitbox = PrefabPool.Instance!.Spawn(weakCollider, player.position + player.up * reach, Quaternion.identity);
        hitbox.transform.up = rushDirection;
        StretchForward(hitbox.transform, player, reachScale);
        if (zone)
        {
            hitbox.transform.localScale = Vector3.Scale(hitbox.transform.localScale, new Vector3(zoneRushWidthMultiplier, 1f, 1f));
        }

        MeleeAugmentUtility.ApplyRangeScale(hitbox.transform);
        Vector3 hitboxOffset = hitbox.transform.position - player.position;

        GameObject effect = null;
        if (effectObject != null)
        {
            effect = PrefabPool.Instance!.Spawn(effectObject, player.position + player.up * reach, Quaternion.identity, player);
            effect.transform.up = rushDirection;
            effect.transform.localScale = Vector3.Scale(effect.transform.localScale, new Vector3(1f, reachScale, 1f));
            MeleeAugmentUtility.ApplyRangeScale(effect.transform);
            effect.GetComponent<IAttackAnimator>()?.PlayAnimation();
        }

        AudioSystem.Play(AudioSystem.Sound.Slash_IceEmpowered);
        rushHits.Clear();
        rushing = true;
        zoneRush = zone;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            player.position = Vector2.Lerp(start, destination, t);
            hitbox.transform.position = player.position + hitboxOffset;
            elapsed += Time.deltaTime;
            yield return null;
        }

        player.position = destination;
        rushing = false;
        zoneRush = false;

        PrefabPool.Instance!.Release(hitbox);
        if (effect != null)
        {
            PrefabPool.Instance!.Release(effect);
        }
    }

    /// <summary>One thrust. <paramref name="reach"/> is the forward stretch; <paramref name="speed"/> divides its duration.</summary>
    private IEnumerator Swing(Transform player, float reach, float speed)
    {
        float offset = MeleeAugmentUtility.ScaleDistance(distanceFromPlayer);
        float duration = MeleeAugmentUtility.ScaleSwingDuration(swingDuration) / Mathf.Max(0.01f, speed);
        Vector3 spawnPos = player.position + player.up * offset;

        GameObject weaponHitbox = PrefabPool.Instance!.Spawn(weakCollider, spawnPos, Quaternion.identity);
        Animator anim = weaponHitbox.GetComponentInChildren<Animator>();
        weaponHitbox.transform.up = player.up;

        // Stretch forward only: scaling local Y lengthens the thrust, X is left alone so it never widens.
        StretchForward(weaponHitbox.transform, player, reach);
        MeleeAugmentUtility.ApplyRangeScale(weaponHitbox.transform);

        float elapsedTime = 0f;

        GameObject effect = null;
        if (effectObject != null)
        {
            effect = PrefabPool.Instance!.Spawn(effectObject, spawnPos, Quaternion.identity, player);
            effect.transform.up = player.up;
            effect.transform.localScale = Vector3.Scale(effect.transform.localScale, new Vector3(1f, reach, 1f));
            MeleeAugmentUtility.ApplyRangeScale(effect.transform);
            AudioSystem.Play(AudioSystem.Sound.Slash_IceEmpowered);
            IAttackAnimator attackAnimator = effect.GetComponent<IAttackAnimator>();
            attackAnimator.PlayAnimation();
        }
        else
        {
            anim.Play(animName);
        }

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        PrefabPool.Instance!.Release(weaponHitbox);
        if (effect != null)
        {
            PrefabPool.Instance!.Release(effect);
        }
    }

    /// <summary>
    /// Lengthens a hitbox along its local forward (+Y) axis, then slides it forward so the near edge stays
    /// where it was. Without the slide, scaling a box whose offset is forward of its origin also grows it
    /// backwards through the player.
    /// </summary>
    private void StretchForward(Transform hitbox, Transform player, float reach)
    {
        hitbox.localScale = Vector3.Scale(hitbox.localScale, new Vector3(1f, reach, 1f));

        BoxCollider2D box = hitbox.GetComponent<BoxCollider2D>();
        if (box == null)
        {
            return;
        }

        float nearEdge = box.offset.y - box.size.y * 0.5f;
        hitbox.position += player.up * (-nearEdge * (reach - 1f));
    }

    /// <remarks>Combo wins over Zone if both are somehow owned.</remarks>
    public void Strike(Transform player, HashSet<UpgradeType> upgrades)
    {
        bool combo = upgrades.Contains(UpgradeType.Ice_Combo);
        float reach = combo ? reachScale * comboReachMultiplier
            : upgrades.Contains(UpgradeType.Ice_Zone) ? reachScale * zoneReachMultiplier
            : reachScale;
        StartCoroutine(Swing(player, reach, combo ? comboSpeedMultiplier : 1f));
    }

    /// <summary>Combo's charge: a quick string of short jabs along the facing instead of the rush.</summary>
    private IEnumerator JabFlurry(Transform player)
    {
        float reach = reachScale * comboReachMultiplier;
        float jabLength = MeleeAugmentUtility.ScaleSwingDuration(swingDuration) / comboSpeedMultiplier;
        jabbingUntil = Time.time + comboJabInterval * comboJabs + jabLength;

        for (int i = 0; i < comboJabs; i++)
        {
            StartCoroutine(Swing(player, reach, comboSpeedMultiplier));
            yield return new WaitForSeconds(comboJabInterval);
        }
    }

    public float OnTap(Transform player, HashSet<UpgradeType> upgrades)
    {
        // A charge release arrives here too (ReleaseChargeAttack dispatches to OnTap); isCharging tells
        // them apart. The rush goes where the player faces — no seek-and-step, the aim is the point.
        bool combo = upgrades.Contains(UpgradeType.Ice_Combo);

        if (isCharging)
        {
            float charge = ChargeProgress;
            ResetCharge();
            if (combo)
            {
                StartCoroutine(JabFlurry(player));
            }
            else
            {
                StartCoroutine(Rush(player, charge, upgrades.Contains(UpgradeType.Ice_Zone)));
            }

            return rushCooldown;
        }

        float cooldown = combo ? meleeCooldown / comboSpeedMultiplier : meleeCooldown;

        float seekRadius = MeleeAugmentUtility.ScaleSeekRadius(attackRadius);
        if (!ActiveEnemyRegistry.TryGetNearest(player.position, seekRadius, out EnemyController nearestEnemy, out float shortestDistance))
        {
            Strike(player, upgrades);
            return cooldown;
        }

        Vector2 direction = ((Vector2)nearestEnemy.transform.position - (Vector2)player.position).normalized;
        player.up = direction;

        Vector2 dashPosition = (Vector2)player.position + direction * (shortestDistance * dashFactor);
        player.position = dashPosition;
        Strike(player, upgrades);
        return cooldown;
    }

    public void Cleave(Transform player, HashSet<UpgradeType> upgrades)
    {
        StartCoroutine(PlayCleave(player, upgrades));
    }

    private IEnumerator PlayCleave(Transform player, HashSet<UpgradeType> upgrades)
    {
        bool applyCleaveChill = upgrades.Contains(UpgradeType.Ice_EmpowerMelee);
        MeleeAugmentUtility.DamageEnemiesInRadius(player.position, MeleeAugmentUtility.ScaleSeekRadius(cleaveRadius), enemy =>
        {
            enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Ice, GameManager.Instance.GetEffectiveBaseDamage()),
                new MoveType(Element.Ice, AttackKind.MeleeStrike));
            if (applyCleaveChill)
            {
                GameManager.Instance.AddEffect(enemy, GameManager.EnemyEffect.Chill, chillDuration);
            }
        });

        AudioSystem.Play(AudioSystem.Sound.Slash_IceBasic);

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
        if (rushing && !rushHits.Add(enemy))
        {
            return;
        }

        float multiplier = rushing ? rushDamageMultiplier : Jabbing ? comboJabDamageMultiplier : meleeDamageMultiplier;
        float damage = GameManager.Instance.GetEffectiveBaseDamage() * multiplier;
        enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Ice, damage),
            new MoveType(Element.Ice, AttackKind.MeleeStrike));

        GameManager.Instance.AddEffect(enemy, GameManager.EnemyEffect.Chill, chillDuration);

        // Zone: the wide rush bulldozes what it hits out along its own line.
        if (zoneRush)
        {
            enemy.ApplyPull((Vector2)enemy.transform.position + rushDirection, zoneShoveForce);
        }
    }

    float flightTime = 0f;

    public void OnRangedFlight(Transform player, SwordProjectile sword, HashSet<UpgradeType> upgrades)
    {
        flightTime = (flightTime += Time.deltaTime) % fieldSpawnInterval;
        if (flightTime < Time.deltaTime && upgrades.Contains(UpgradeType.Ice_RangedChill))
        {
            IceChillField field = PrefabPool.Instance!.Spawn(chillFieldObject, sword.transform.position, Quaternion.identity).GetComponent<IceChillField>();
            field.transform.up = sword.transform.up; // align so the frost drifts backward along the blade's path, reading as a trail rather than a static pool
            field.lingerDuration = fieldDuration;
            field.BeginEffect();
        }
    }

    public void OnRangedHit(Transform player, SwordProjectile sword, Transform hitSource, EnemyController enemy, HashSet<UpgradeType> upgrades)
    {
        enemy.TakeDamage(GameManager.Instance.CalculateDamage(enemy.element, Element.Ice, GameManager.Instance.GetEffectiveBaseDamage() * GameManager.Instance.GetEffectiveRangedMultiplier()),
            new MoveType(Element.Ice, AttackKind.Ranged));
    }


    public float AutoAimRadius => autoAimRadius;
}
