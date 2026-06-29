#nullable enable

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Snapshot of player elemental build for wave composition.</summary>
public class PlayerLoadoutSnapshot
{
    public HashSet<Element> UnlockedElements { get; } = new HashSet<Element>();
    public Element DominantElement { get; private set; } = Element.Physical;

    public static PlayerLoadoutSnapshot Capture()
    {
        var snapshot = new PlayerLoadoutSnapshot();
        snapshot.UnlockedElements.Add(Element.Physical);

        var elementWeights = new Dictionary<Element, int>();

        GearManager? gear = Object.FindFirstObjectByType<GearManager>();
        if (gear != null)
        {
            foreach (var slot in gear.GetSlots())
            {
                if (!slot.HasValue) continue;
                Element? el = GearTileToElement(slot.Value);
                if (el == null) continue;
                snapshot.UnlockedElements.Add(el.Value);
                elementWeights[el.Value] = elementWeights.GetValueOrDefault(el.Value) + 2;
            }
        }

        if (ElementManager.Instance != null)
        {
            foreach (UpgradeType upgrade in ElementManager.Instance.GetActiveUpgrades())
            {
                Element? el = ElementExtensions.TryParseUpgradePrefix(upgrade.ToString());
                if (el == null) continue;
                snapshot.UnlockedElements.Add(el.Value);
                elementWeights[el.Value] = elementWeights.GetValueOrDefault(el.Value) + 1;
            }
        }

        if (elementWeights.Count > 0)
        {
            snapshot.DominantElement = elementWeights
                .OrderByDescending(kv => kv.Value)
                .First().Key;
        }

        return snapshot;
    }

    private static Element? GearTileToElement(GearTile tile)
    {
        return tile switch
        {
            GearTile.Fire => Element.Fire,
            GearTile.Ice => Element.Ice,
            GearTile.Lightning => Element.Lightning,
            _ => null
        };
    }
}
