#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// An instant straight beam: everything on the line takes the hit at once, the line stops at the first
/// wall, and a pooled visual is laid along it.
/// </summary>
/// <remarks>
/// Shared by Fire's beams and the Dark brute's void ray. The visual prefab is authored as a beam one unit
/// long and one unit wide, extending along its local +Y from its pivot; this only places, aims and
/// stretches it, and the flash itself is the prefab's own clip.
/// </remarks>
public static class BeamStrike
{
    private static readonly HashSet<EnemyController> Struck = new();
    private static int _arenaMask = -1;

    /// <summary>Fires the beam and returns how far it reached before a wall stopped it.</summary>
    public static float Fire(Vector2 origin, Vector2 direction, float length, float width,
        GameObject? visualPrefab, float visualLifetime, Action<EnemyController> onHit)
    {
        if (_arenaMask < 0)
        {
            _arenaMask = LayerMask.GetMask("Arena");
        }

        direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
        float radius = width * 0.5f;

        // The beam stops where its centre line meets a wall. Casting its full width instead would stop a
        // wide beam dead whenever the player stands beside a wall: the cast starts already touching it.
        RaycastHit2D wall = Physics2D.Raycast(origin, direction, length, _arenaMask);
        if (wall.collider != null)
        {
            length = wall.distance;
        }

        // One hit per enemy, however many colliders it has.
        Struck.Clear();
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(origin, radius, direction, length))
        {
            if (hit.collider == null || !hit.collider.CompareTag("Enemy"))
            {
                continue;
            }

            EnemyController? enemy = hit.collider.GetComponent<EnemyController>();
            if (enemy != null && Struck.Add(enemy))
            {
                onHit(enemy);
            }
        }

        if (visualPrefab != null && PrefabPool.Instance != null)
        {
            GameObject beam = PrefabPool.Instance.Spawn(visualPrefab, origin, Quaternion.identity);
            beam.transform.up = direction;
            beam.transform.localScale = new Vector3(width, length, 1f);
            beam.GetComponent<PooledInstance>()?.ReleaseAfter(visualLifetime);
        }

        return length;
    }
}
