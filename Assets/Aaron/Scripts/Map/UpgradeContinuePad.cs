#nullable enable

using UnityEngine;

/// <summary>Exit pad in upgrade hub — player walks here to continue the run.</summary>
[RequireComponent(typeof(Collider2D))]
public class UpgradeContinuePad : MonoBehaviour
{
    private void Awake()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerGameplayPawn>() == null &&
            other.GetComponentInParent<PlayerController>() == null)
        {
            return;
        }
        RunManager.Instance?.HandleUpgradeComplete();
    }
}
