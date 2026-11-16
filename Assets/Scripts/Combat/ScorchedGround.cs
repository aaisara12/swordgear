#nullable enable

using UnityEngine;

/// <summary>
/// A patch of burning floor, left by Fire's attacks with Scorch (<c>Fire_Scorch</c>): every enemy standing
/// on it keeps burning.
/// </summary>
/// <remarks>
/// The patch is authored as a unit shape: a circle one unit across, centred on the pivot, or a box one unit
/// wide and one unit long running up +Y from the pivot (the same convention as <see cref="BeamStrike"/>).
/// The spawner sizes it through its scale, so the burning area is the attack's own footprint. The look, the
/// glow dying down and the fade all live in the prefab's clip; this only burns. Burn refreshes rather than
/// stacks, so overlapping patches don't multiply the damage.
/// </remarks>
public class ScorchedGround : MonoBehaviour, IPoolReset
{
    private enum Shape { Circle, Box }

    [SerializeField] private Shape shape;
    [Tooltip("Seconds before the patch returns to the pool. Match its clip length.")]
    [SerializeField] private float lifetime = 2.5f;
    [SerializeField] private float tickInterval = 0.25f;
    [Tooltip("Burn ticks (one a second) handed to an enemy standing here: how long it keeps burning after stepping off.")]
    [SerializeField] private int burnTicks = 2;

    private float nextTick;

    public void OnSpawned()
    {
        nextTick = 0f;
        GetComponent<PooledInstance>()?.ReleaseAfter(lifetime);
    }

    public void OnReleased()
    {
    }

    private void Update()
    {
        if (Time.time < nextTick || GameManager.Instance == null)
        {
            return;
        }

        nextTick = Time.time + tickInterval;

        // In the patch's own space the shape is the unit circle or the unit box, whatever it was scaled to.
        foreach (EnemyController enemy in ActiveEnemyRegistry.All)
        {
            if (enemy == null)
            {
                continue;
            }

            Vector2 local = transform.InverseTransformPoint(enemy.transform.position);
            bool inside = shape == Shape.Circle
                ? local.sqrMagnitude <= 0.25f
                : Mathf.Abs(local.x) <= 0.5f && local.y >= 0f && local.y <= 1f;

            if (inside)
            {
                GameManager.Instance.AddEffect(enemy, GameManager.EnemyEffect.Burn, burnTicks);
            }
        }
    }
}
