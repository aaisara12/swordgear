#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows next 3 combat previews (minimap + element icons) during upgrade hub.</summary>
public class LevelPreviewPanel : MonoBehaviour
{
    [SerializeField] private GameObject? root;
    [SerializeField] private RawImage[] previewImages = System.Array.Empty<RawImage>();
    [SerializeField] private TMP_Text[] elementLabels = System.Array.Empty<TMP_Text>();
    [SerializeField] private ArenaLayoutTemplate? fallbackLayout;

    public void Show()
    {
        if (root != null) root.SetActive(true);
        RefreshFromRun();
    }

    public void Hide()
    {
        if (root != null) root.SetActive(false);
    }

    public void RefreshFromRun()
    {
        IReadOnlyList<CombatEncounter> previews =
            RunManager.Instance?.PreviewBlock ?? System.Array.Empty<CombatEncounter>();

        for (int i = 0; i < previewImages.Length; i++)
        {
            if (i < previews.Count)
            {
                RenderPreview(previewImages[i], previews[i]);
                if (i < elementLabels.Length && elementLabels[i] != null)
                {
                    elementLabels[i].text = previews[i].Preview.PrimaryElement.ToString();
                }
            }
            else if (previewImages[i] != null)
            {
                previewImages[i].texture = null;
                if (i < elementLabels.Length && elementLabels[i] != null)
                {
                    elementLabels[i].text = string.Empty;
                }
            }
        }
    }

    public void Configure(
        GameObject panelRoot,
        RawImage[] images,
        TMP_Text[] labels,
        ArenaLayoutTemplate? layout)
    {
        root = panelRoot;
        previewImages = images;
        elementLabels = labels;
        fallbackLayout = layout;
    }

    private void RenderPreview(RawImage? image, CombatEncounter encounter)
    {
        if (image == null) return;

        GameObject? prefab = fallbackLayout?.LevelPrefab;
        if (prefab == null) return;

        GameObject temp = Instantiate(prefab);
        temp.SetActive(false);
        (Texture2D? tex, _, bool hasContent) = MinimapMapGenerator.Generate(temp);
        if (hasContent && tex != null)
        {
            image.texture = tex;
        }
        Destroy(temp);
    }
}
