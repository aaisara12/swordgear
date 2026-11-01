#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared melee augment helpers so elemental weapons apply range/attack-speed the same way.
/// </summary>
public static class MeleeAugmentUtility
{
    private static readonly List<EnemyController> _radiusScanBuffer = new();

    public static void DamageEnemiesInRadius(Vector2 origin, float radius, Action<EnemyController> onHit)
    {
        // Snapshot first: onHit can kill an enemy, which unregisters it from ActiveEnemyRegistry.All
        // (the same list) mid-enumeration and would otherwise throw InvalidOperationException.
        _radiusScanBuffer.Clear();
        _radiusScanBuffer.AddRange(ActiveEnemyRegistry.All);

        float radiusSqr = radius * radius;
        foreach (EnemyController enemy in _radiusScanBuffer)
        {
            if (enemy == null) continue;
            if (((Vector2)enemy.transform.position - origin).sqrMagnitude > radiusSqr) continue;

            onHit(enemy);
        }
    }

    public static float RangeMultiplier =>
        PlayerStatModifiers.Instance != null ? PlayerStatModifiers.Instance.MeleeRangeMultiplier : 1f;

    public static float AttackSpeedMultiplier =>
        PlayerStatModifiers.Instance != null
            ? Mathf.Max(0.05f, PlayerStatModifiers.Instance.AttackSpeedMultiplier)
            : 1f;

    public static float ScaleDistance(float baseDistance) => baseDistance * RangeMultiplier;

    public static float ScaleSeekRadius(float baseRadius) => baseRadius * RangeMultiplier;

    public static float ScaleSwingDuration(float baseDuration) => baseDuration / AttackSpeedMultiplier;

    public static float ScaleCooldown(float baseCooldown) => baseCooldown / AttackSpeedMultiplier;

    /// <summary>
    /// Where a straight move of <paramref name="distance"/> actually ends: the full way, or
    /// <paramref name="wallMargin"/> short of the first <paramref name="blockers"/> collider in the way.
    /// For moves that set the position outright (blinks, rushes, dashes) and would otherwise end inside a wall.
    /// </summary>
    public static Vector2 ClampToWall(Vector2 origin, Vector2 direction, float distance, LayerMask blockers, float wallMargin)
    {
        RaycastHit2D hit = Physics2D.Raycast(origin, direction, distance, blockers);
        return hit.collider == null
            ? origin + direction * distance
            : origin + direction * Mathf.Max(0f, hit.distance - wallMargin);
    }

    public static Vector3 ForwardOffset(Transform player, float baseDistance) =>
        player.position + player.up * ScaleDistance(baseDistance);

    public static void ApplyRangeScale(Transform? target)
    {
        if (target == null)
        {
            return;
        }

        float range = RangeMultiplier;
        if (Mathf.Approximately(range, 1f))
        {
            return;
        }

        target.localScale = Vector3.Scale(target.localScale, new Vector3(range, range, 1f));
    }
}
