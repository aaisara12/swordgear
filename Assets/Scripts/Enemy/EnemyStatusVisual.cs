#nullable enable

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Per-enemy status tint so Burn / Chill / Static read at a glance. The effect classes are singleton
/// flyweights and can't hold per-enemy state, so they toggle this component (added on demand) instead.
/// No new art — it multiplies the enemy sprites' colour, animated differently per status so the three are
/// distinguishable (previously Chill and Static were both just a slow with no visual):
///   Burn   = orange, fast fiery flicker
///   Static = yellow, faster erratic flicker
///   Chill  = blue, steady (frozen)
/// When several are active at once the highest-priority one (Burn > Static > Chill) shows.
/// </summary>
public class EnemyStatusVisual : MonoBehaviour
{
    private SpriteRenderer[]? _sprites;
    private Color[]? _baseColors;
    private readonly HashSet<GameManager.EnemyEffect> _active = new();
    private float _time;

    // Attack wind-up "telegraph" — takes visual priority over status tints while an enemy charges an attack.
    private bool _charging;
    private Color _chargeColor = Color.white;

    private void Awake()
    {
        _sprites = GetComponentsInChildren<SpriteRenderer>(true);
        _baseColors = new Color[_sprites.Length];
        for (int i = 0; i < _sprites.Length; i++)
        {
            _baseColors[i] = _sprites[i] != null ? _sprites[i].color : Color.white;
        }
    }

    /// <summary>Toggle a status tint on an enemy. Adds the component on first use; a no-op clear on an
    /// enemy that never had a visual does nothing.</summary>
    public static void Apply(EnemyController enemy, GameManager.EnemyEffect effect, bool on)
    {
        if (enemy == null)
        {
            return;
        }

        EnemyStatusVisual? vis = enemy.GetComponent<EnemyStatusVisual>();
        if (vis == null)
        {
            if (!on)
            {
                return;
            }
            vis = enemy.gameObject.AddComponent<EnemyStatusVisual>();
        }

        if (on)
        {
            vis._active.Add(effect);
        }
        else
        {
            vis._active.Remove(effect);
            if (vis._active.Count == 0)
            {
                vis.Restore();
            }
        }
    }

    /// <summary>Toggle the attack-wind-up telegraph on an enemy (adds the component on first use).</summary>
    public static void SetChargeOn(EnemyController enemy, bool on, Color color)
    {
        if (enemy == null)
        {
            return;
        }

        EnemyStatusVisual? vis = enemy.GetComponent<EnemyStatusVisual>();
        if (vis == null)
        {
            if (!on)
            {
                return;
            }
            vis = enemy.gameObject.AddComponent<EnemyStatusVisual>();
        }

        vis._charging = on;
        vis._chargeColor = color;
        if (!on && vis._active.Count == 0)
        {
            vis.Restore();
        }
    }

    private void Update()
    {
        if (_sprites == null || _baseColors == null || (_active.Count == 0 && !_charging))
        {
            return;
        }

        _time += Time.deltaTime;

        Color tint;
        float strength;
        if (_charging)
        {
            // Wind-up telegraph: a fast, bright pulse toward the element colour. Priority over status tints.
            tint = _chargeColor;
            strength = Mathf.Lerp(0.35f, 1f, 0.5f + 0.5f * Mathf.Sin(_time * 22f));
        }
        else
        {
            switch (Dominant())
            {
                case GameManager.EnemyEffect.Burn:
                    tint = new Color(1f, 0.45f, 0.15f);
                    strength = Mathf.Lerp(0.55f, 0.9f, 0.5f + 0.5f * Mathf.Sin(_time * 18f));
                    break;

                case GameManager.EnemyEffect.Static:
                    tint = new Color(1f, 0.95f, 0.25f);
                    strength = 0.6f + 0.3f * Mathf.Abs(Mathf.Sin(_time * 30f) * Mathf.Sin(_time * 12.3f));
                    break;

                default: // Chill
                    tint = new Color(0.45f, 0.7f, 1f);
                    strength = 0.75f; // steady — frozen
                    break;
            }
        }

        for (int i = 0; i < _sprites.Length; i++)
        {
            if (_sprites[i] != null)
            {
                // Lerp the colour *toward* the status hue (not multiply) so it reads even on enemies whose
                // base colour is already saturated in one channel (e.g. the fire enemy is pure red — a
                // multiply could never add orange). Preserve the sprite's original alpha.
                Color target = tint;
                target.a = _baseColors[i].a;
                _sprites[i].color = Color.Lerp(_baseColors[i], target, strength);
            }
        }
    }

    private GameManager.EnemyEffect Dominant()
    {
        if (_active.Contains(GameManager.EnemyEffect.Burn))
        {
            return GameManager.EnemyEffect.Burn;
        }
        if (_active.Contains(GameManager.EnemyEffect.Static))
        {
            return GameManager.EnemyEffect.Static;
        }
        return GameManager.EnemyEffect.Chill;
    }

    private void Restore()
    {
        if (_sprites == null || _baseColors == null)
        {
            return;
        }
        for (int i = 0; i < _sprites.Length; i++)
        {
            if (_sprites[i] != null)
            {
                _sprites[i].color = _baseColors[i];
            }
        }
    }
}
