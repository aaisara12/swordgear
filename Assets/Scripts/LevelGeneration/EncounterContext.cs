#nullable enable

using Shop;

/// <summary>Runtime context for composing waves when entering a combat step.</summary>
public class EncounterContext
{
    public CombatEncounter Encounter { get; }
    public PlayerLoadoutSnapshot Loadout { get; }
    public int CycleCount { get; }
    public AugmentQualityTier AugmentTier { get; }

    public EncounterContext(
        CombatEncounter encounter,
        PlayerLoadoutSnapshot loadout,
        int cycleCount,
        AugmentQualityTier augmentTier)
    {
        Encounter = encounter;
        Loadout = loadout;
        CycleCount = cycleCount;
        AugmentTier = augmentTier;
    }
}
