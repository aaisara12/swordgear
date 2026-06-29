#nullable enable

using UnityEngine;

/// <summary>Portal the player enters to leave the arena after waves clear.</summary>
[RequireComponent(typeof(Collider2D))]
public class LevelExitPortal : MonoBehaviour
{
    private bool _active;
    private LevelLoader? _loader;
    private static Sprite? s_fallbackSprite;

    private void Awake()
    {
        EnsureVisibleVisual();
    }

    public void Activate(LevelLoader loader)
    {
        _loader = loader;
        _active = true;
        EnsureVisibleVisual();
        gameObject.SetActive(true);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_active || _loader == null) return;
        if (other.GetComponent<PlayerGameplayPawn>() == null &&
            other.GetComponentInParent<PlayerController>() == null)
        {
            return;
        }

        _active = false;
        _loader.NotifyPlayerExitedPortal();
    }

    private void EnsureVisibleVisual()
    {
        var renderer = GetComponent<SpriteRenderer>();
        if (renderer == null)
        {
            renderer = gameObject.AddComponent<SpriteRenderer>();
        }

        if (renderer.sprite == null)
        {
            if (s_fallbackSprite == null)
            {
                var tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                s_fallbackSprite = Sprite.Create(
                    tex,
                    new Rect(0, 0, 1, 1),
                    new Vector2(0.5f, 0.5f),
                    1f);
            }

            renderer.sprite = s_fallbackSprite;
        }

        renderer.color = new Color(0.3f, 0.9f, 1f, 0.9f);
        renderer.sortingOrder = 50;
        transform.localScale = Vector3.one * 1.6f;
    }
}
