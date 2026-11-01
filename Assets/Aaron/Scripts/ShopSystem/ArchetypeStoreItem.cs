#nullable enable

using UnityEngine;

namespace Shop
{
    /// <summary>
    /// An element's archetype: a one-time element upgrade that reshapes how the weapon plays. Each element
    /// has two, and taking one hides the other for the rest of the run.
    /// </summary>
    /// <remarks>
    /// aisara => Ownership is read from <see cref="ElementManager"/>, which already mirrors the inventory,
    /// so the lock needs no state of its own and a fresh run (which clears the inventory) lifts it for free.
    /// The behaviour lives in the element's weapon as an <c>upgrades.Contains(...)</c> branch, like every
    /// other element upgrade.
    /// </remarks>
    [CreateAssetMenu(fileName = "ArchetypeStoreItem", menuName = "Scriptable Objects/Archetype Store Item")]
    public class ArchetypeStoreItem : ElementUpgradeLoadableStoreItem
    {
        [SerializeField] private UpgradeType sibling;

        public UpgradeType Sibling => sibling;

        public override bool IsOfferable =>
            UpgradeTypeSerializer.TryGetElement(ElementUpgrade, out Element element)
            && GearManager.IsElementEquipped(element)
            && !IsOwned(ElementUpgrade)
            && !IsOwned(sibling);

        private static bool IsOwned(UpgradeType upgrade) =>
            ElementManager.Instance != null && ElementManager.Instance.HasUpgrade(upgrade);
    }
}
