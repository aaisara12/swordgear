#nullable enable

using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ensures upgrade-hub flow + UI exist on Shop_Arena when the prefab was not hand-wired in editor.
/// </summary>
public class UpgradeHubBootstrap : MonoBehaviour
{
    [SerializeField] private TriggerEventChannelSO? showAugmentChannel;
    [SerializeField] private GameObject? goldShopUiPrefab;
    [SerializeField] private ArenaLayoutTemplate? previewFallbackLayout;

    private void Awake()
    {
        if (GetComponentInChildren<UpgradeFlowController>() != null)
        {
            return;
        }

        UpgradeFlowController flow = gameObject.AddComponent<UpgradeFlowController>();
        UpgradeContinuePad continuePad = EnsureContinuePad();
        UpgradeHubPanels panels = EnsurePanels();
        flow.Configure(showAugmentChannel, continuePad, panels);
        CreateZone(transform, "Zone_Shop", new Vector3(0f, 2f, 0f), new Vector2(4f, 3f), UpgradePanelType.Shop, flow);
        CreateZone(transform, "Zone_Stats", new Vector3(-3f, -4f, 0f), new Vector2(3f, 3f), UpgradePanelType.Stats, flow);
        CreateZone(transform, "Zone_Gear", new Vector3(-6f, 0f, 0f), new Vector2(3f, 3f), UpgradePanelType.Gear, flow);
        CreateZone(transform, "Zone_Augments", new Vector3(3f, -4f, 0f), new Vector2(3f, 3f), UpgradePanelType.AugmentGallery, flow);
        CreateZone(transform, "Zone_Preview", new Vector3(6f, 0f, 0f), new Vector2(3f, 3f), UpgradePanelType.LevelPreview, flow);
    }

    private UpgradeHubPanels EnsurePanels()
    {
        var overlay = new GameObject("UpgradeHubOverlay");
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        overlay.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        overlay.AddComponent<GraphicRaycaster>();

        GameObject? gearRoot = FindGearCanvasRoot();
        GameObject shopPanel = EnsureShopPanel(overlay.transform);
        GameObject statsPanel = CreateStatsPanel(overlay.transform);
        GameObject augmentPanel = CreateAugmentGalleryPanel(overlay.transform);
        LevelPreviewPanel previewPanel = CreatePreviewPanel(overlay.transform);

        if (gearRoot != null) gearRoot.SetActive(false);
        shopPanel.SetActive(false);
        statsPanel.SetActive(false);
        augmentPanel.SetActive(false);

        return new UpgradeHubPanels
        {
            ShopPanel = shopPanel,
            StatsPanel = statsPanel,
            GearPanel = gearRoot,
            AugmentGalleryPanel = augmentPanel,
            LevelPreviewPanel = previewPanel
        };
    }

    private GameObject? FindGearCanvasRoot()
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name.Contains("GearEditorShopCanvas"))
            {
                return child.gameObject;
            }
        }
        return null;
    }

    private GameObject EnsureShopPanel(Transform overlayRoot)
    {
        if (goldShopUiPrefab != null)
        {
            var shop = Instantiate(goldShopUiPrefab, overlayRoot);
            shop.name = "GoldShopPanel";
            return shop;
        }

        return CreatePlaceholderPanel(overlayRoot, "ShopPanel", "Gold Shop\n(walk zone)");
    }

    private static GameObject CreateStatsPanel(Transform overlayRoot)
    {
        return CreatePlaceholderPanel(overlayRoot, "StatsPanel", "Run Stats\n(augments + gear)");
    }

    private static GameObject CreateAugmentGalleryPanel(Transform overlayRoot)
    {
        return CreatePlaceholderPanel(overlayRoot, "AugmentGalleryPanel", "Augments This Run");
    }

    private LevelPreviewPanel CreatePreviewPanel(Transform overlayRoot)
    {
        var root = new GameObject("LevelPreviewPanel");
        root.transform.SetParent(overlayRoot, false);
        var rt = root.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var panel = root.AddComponent<LevelPreviewPanel>();
        var images = new RawImage[3];
        var labels = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            var slot = new GameObject($"PreviewSlot{i + 1}");
            slot.transform.SetParent(root.transform, false);
            var slotRt = slot.AddComponent<RectTransform>();
            slotRt.anchorMin = new Vector2(0.1f + i * 0.28f, 0.35f);
            slotRt.anchorMax = new Vector2(0.32f + i * 0.28f, 0.85f);
            slotRt.offsetMin = Vector2.zero;
            slotRt.offsetMax = Vector2.zero;

            var imgGo = new GameObject("Image");
            imgGo.transform.SetParent(slot.transform, false);
            var imgRt = imgGo.AddComponent<RectTransform>();
            imgRt.anchorMin = Vector2.zero;
            imgRt.anchorMax = Vector2.one;
            imgRt.offsetMin = Vector2.zero;
            imgRt.offsetMax = new Vector2(0f, -24f);
            images[i] = imgGo.AddComponent<RawImage>();

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(slot.transform, false);
            var labelRt = labelGo.AddComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(1f, 0.2f);
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;
            var tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 18;
            labels[i] = tmp;
        }

        panel.Configure(root, images, labels, previewFallbackLayout);
        root.SetActive(false);
        return panel;
    }

    private static GameObject CreatePlaceholderPanel(Transform parent, string name, string label)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var bg = go.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.08f, 0.12f, 0.92f);

        var textGo = new GameObject("Label");
        textGo.transform.SetParent(go.transform, false);
        var textRt = textGo.AddComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(16f, 16f);
        textRt.offsetMax = new Vector2(-16f, -16f);
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 28;
        return go;
    }

    private UpgradeContinuePad EnsureContinuePad()
    {
        Transform? existing = transform.Find("UpgradeContinuePad");
        if (existing != null && existing.TryGetComponent(out UpgradeContinuePad pad))
        {
            return pad;
        }

        var go = new GameObject("UpgradeContinuePad");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -8f, 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(3f, 2f);
        return go.AddComponent<UpgradeContinuePad>();
    }

    private static void CreateZone(
        Transform root,
        string name,
        Vector3 localPos,
        Vector2 size,
        UpgradePanelType panelType,
        UpgradeFlowController flow)
    {
        Transform? existing = root.Find(name);
        GameObject go = existing != null ? existing.gameObject : new GameObject(name);
        if (existing == null)
        {
            go.transform.SetParent(root, false);
        }
        go.transform.localPosition = localPos;

        var col = go.GetComponent<BoxCollider2D>() ?? go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;

        var trigger = go.GetComponent<UpgradeZoneTrigger>() ?? go.AddComponent<UpgradeZoneTrigger>();
        trigger.Configure(panelType, flow);
    }
}

public struct UpgradeHubPanels
{
    public GameObject? ShopPanel;
    public GameObject? StatsPanel;
    public GameObject? GearPanel;
    public GameObject? AugmentGalleryPanel;
    public LevelPreviewPanel? LevelPreviewPanel;
}
