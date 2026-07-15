#nullable enable

using UnityEngine;

/// <summary>
/// Per-enemy status VFX so burn / chill / static read on the enemy at a glance. Each active status shows its
/// own looping particle effect — fire (burn), frost (chill), sparks (static) — parented to the enemy. The
/// effects are independent, so a burning-AND-shocked enemy shows both at once (a single tint could only pick
/// one). Purely cosmetic; the flyweight effect singletons can't hold per-enemy state, so this lives per enemy.
///
/// Deliberately uses separate VFX GameObjects rather than the sprite colour, so status never fights the
/// charge-up telegraph (which owns the sprite colour) or the hit-flash (which owns the material).
/// </summary>
public class EnemyStatusVisual : MonoBehaviour
{
    private static GameObject? _burnPrefab;
    private static GameObject? _chillPrefab;
    private static GameObject? _staticPrefab;
    private static bool _prefabsLoaded;

    private GameObject? _burnVfx;
    private GameObject? _chillVfx;
    private GameObject? _staticVfx;

    /// <summary>Gets (or lazily adds) the status-visual component on an enemy.</summary>
    public static EnemyStatusVisual For(EnemyController enemy)
    {
        EnemyStatusVisual? v = enemy.GetComponent<EnemyStatusVisual>();
        if (v == null)
        {
            v = enemy.gameObject.AddComponent<EnemyStatusVisual>();
        }

        return v;
    }

    private static void EnsurePrefabsLoaded()
    {
        if (_prefabsLoaded)
        {
            return;
        }

        _burnPrefab = Resources.Load<GameObject>("EnemyBurnVFX");
        _chillPrefab = Resources.Load<GameObject>("EnemyChillVFX");
        _staticPrefab = Resources.Load<GameObject>("EnemyStaticVFX");
        _prefabsLoaded = true;
    }

    public void SetBurn(bool on)
    {
        EnsurePrefabsLoaded();
        _burnVfx = Apply(_burnVfx, _burnPrefab, on);
    }

    public void SetChill(bool on)
    {
        EnsurePrefabsLoaded();
        _chillVfx = Apply(_chillVfx, _chillPrefab, on);
    }

    public void SetStatic(bool on)
    {
        EnsurePrefabsLoaded();
        _staticVfx = Apply(_staticVfx, _staticPrefab, on);
    }

    /// <summary>Lazily spawns the effect on first activation, then toggles it; returns the instance slot.</summary>
    private GameObject? Apply(GameObject? instance, GameObject? prefab, bool on)
    {
        if (instance == null)
        {
            if (!on || prefab == null)
            {
                return null; // nothing to turn off, or no prefab wired
            }

            instance = Instantiate(prefab, transform);
            instance.transform.localPosition = Vector3.zero;
            RebaseSorting(instance);
        }

        if (instance.activeSelf != on)
        {
            instance.SetActive(on);
        }

        return instance;
    }

    /// <summary>Render the effect (and any sub-emitters) just in front of the enemy's own sprite.</summary>
    private void RebaseSorting(GameObject vfx)
    {
        SpriteRenderer? sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite == null)
        {
            return;
        }

        foreach (ParticleSystemRenderer pr in vfx.GetComponentsInChildren<ParticleSystemRenderer>(true))
        {
            pr.sortingLayerID = sprite.sortingLayerID;
            pr.sortingOrder = sprite.sortingOrder + 1;
        }
    }
}
