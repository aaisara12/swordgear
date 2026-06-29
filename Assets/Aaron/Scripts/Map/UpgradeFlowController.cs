#nullable enable

using UnityEngine;

/// <summary>Upgrade hub flow: immediate augment on enter, roam zones, exit pad continues run.</summary>
public class UpgradeFlowController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject? shopPanel;
    [SerializeField] private GameObject? statsPanel;
    [SerializeField] private GameObject? gearPanel;
    [SerializeField] private GameObject? augmentGalleryPanel;
    [SerializeField] private LevelPreviewPanel? levelPreviewPanel;

    [Header("Exit")]
    [SerializeField] private UpgradeContinuePad? continuePad;

    [Header("Augment")]
    [SerializeField] private TriggerEventChannelSO? showAugmentChannel;

    private bool _roamEnabled;
    private bool _augmentTriggered;

    public void Configure(TriggerEventChannelSO? augmentChannel, UpgradeContinuePad? pad)
    {
        showAugmentChannel = augmentChannel;
        continuePad = pad;
    }

    public void Configure(
        TriggerEventChannelSO? augmentChannel,
        UpgradeContinuePad? pad,
        UpgradeHubPanels panels)
    {
        showAugmentChannel = augmentChannel;
        continuePad = pad;
        shopPanel = panels.ShopPanel;
        statsPanel = panels.StatsPanel;
        gearPanel = panels.GearPanel;
        augmentGalleryPanel = panels.AugmentGalleryPanel;
        levelPreviewPanel = panels.LevelPreviewPanel;
    }

    private void Start()
    {
        CloseAllPanels();
        TriggerAugmentIfNeeded();
        RunManager.Instance?.OnUpgradeArenaLoaded();
        levelPreviewPanel?.RefreshFromRun();
        _roamEnabled = true;
    }

    private void TriggerAugmentIfNeeded()
    {
        if (_augmentTriggered) return;
        _augmentTriggered = true;
        showAugmentChannel?.RaiseEventTriggered();
    }

    public void OpenPanel(UpgradePanelType type)
    {
        if (!_roamEnabled) return;
        CloseAllPanels();

        switch (type)
        {
            case UpgradePanelType.Shop:
                if (shopPanel != null) shopPanel.SetActive(true);
                break;
            case UpgradePanelType.Stats:
                if (statsPanel != null) statsPanel.SetActive(true);
                break;
            case UpgradePanelType.Gear:
                if (gearPanel != null)
                {
                    gearPanel.SetActive(true);
                    gearPanel.GetComponentInChildren<GearEditorUI>()?.SetEditorOpen(true);
                }
                break;
            case UpgradePanelType.AugmentGallery:
                if (augmentGalleryPanel != null) augmentGalleryPanel.SetActive(true);
                break;
            case UpgradePanelType.LevelPreview:
                levelPreviewPanel?.Show();
                break;
        }
    }

    public void CloseAllPanels()
    {
        if (shopPanel != null) shopPanel.SetActive(false);
        if (statsPanel != null) statsPanel.SetActive(false);
        if (gearPanel != null)
        {
            gearPanel.GetComponentInChildren<GearEditorUI>()?.SetEditorOpen(false);
            gearPanel.SetActive(false);
        }
        if (augmentGalleryPanel != null) augmentGalleryPanel.SetActive(false);
        levelPreviewPanel?.Hide();
    }
}
