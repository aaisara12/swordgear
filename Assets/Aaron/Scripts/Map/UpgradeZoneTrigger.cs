#nullable enable

using UnityEngine;

public enum UpgradePanelType
{
    Shop,
    Stats,
    Gear,
    AugmentGallery,
    LevelPreview
}

/// <summary>Walkable zone in the upgrade hub that opens a right-side UI panel.</summary>
[RequireComponent(typeof(Collider2D))]
public class UpgradeZoneTrigger : MonoBehaviour
{
    [SerializeField] private UpgradePanelType panelType = UpgradePanelType.Shop;
    [SerializeField] private UpgradeFlowController? flowController;

    private void Awake()
    {
        if (flowController == null)
        {
            flowController = FindFirstObjectByType<UpgradeFlowController>();
        }
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    public void Configure(UpgradePanelType type, UpgradeFlowController flow)
    {
        panelType = type;
        flowController = flow;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerGameplayPawn>() == null &&
            other.GetComponentInParent<PlayerController>() == null)
        {
            return;
        }
        flowController?.OpenPanel(panelType);
    }
}
