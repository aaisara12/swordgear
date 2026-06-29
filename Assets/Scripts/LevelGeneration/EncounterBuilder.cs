#nullable enable

using UnityEngine;

/// <summary>Builds a <see cref="LevelBlueprint"/> from a queued combat encounter.</summary>
public static class EncounterBuilder
{
    public static LevelBlueprint Build(
        CombatEncounter encounter,
        WaveComposerSettings waveSettings,
        EnemyCatalog enemyCatalog,
        ArenaLayoutTemplate? fallbackLayout)
    {
        var loadout = PlayerLoadoutSnapshot.Capture();
        var augmentTier = ComboSystem.Instance != null
            ? ComboSystem.Instance.GetAugmentQualityTier()
            : Shop.AugmentQualityTier.Low;

        var ctx = new EncounterContext(encounter, loadout, encounter.CycleIndex, augmentTier);
        var waves = WaveComposer.Compose(ctx, waveSettings);

        Debug.Log(
            $"[LevelGen][EncounterBuilder] Combat {encounter.GlobalCombatIndex} cycle={encounter.CycleIndex} " +
            $"theme={encounter.Theme} primary={encounter.Preview.PrimaryElement} " +
            $"first={encounter.IsFirstCombatInRun} waves={waves.Count} " +
            $"fallbackLayout={(fallbackLayout != null ? fallbackLayout.name : "null")}");

        bool openRect = encounter.IsFirstCombatInRun;
        ArenaLayoutResult arena = ArenaLayoutGenerator.Generate(
            encounter.EncounterSeed,
            encounter.CycleIndex,
            encounter.Preview.PrimaryElement,
            openRect,
            visualSourcePrefab: fallbackLayout?.LevelPrefab);

        if (fallbackLayout?.ObstacleCatalog != null)
        {
            ArenaLayoutGenerator.ApplyProps(
                arena.Root,
                arena.Graph,
                fallbackLayout.ObstacleCatalog,
                encounter.EncounterSeed,
                arena.CellWorldSize,
                encounter.CycleIndex);
        }
        else
        {
            Debug.Log("[LevelGen][EncounterBuilder] No obstacle catalog assigned for procedural prop pass.");
        }

        return new LevelBlueprint
        {
            GeneratedRoom = arena.Root,
            Waves = waves,
            EnemyCatalog = enemyCatalog,
            HpScale = 1f + encounter.CycleIndex * waveSettings.hpPerCycleMultiplier,
            IsShopLevel = false,
            IsUpgradeLevel = false,
            PrimaryElement = encounter.Preview.PrimaryElement
        };
    }

    public static LevelBlueprint BuildShopLevel(ArenaLayoutTemplate shopLayout)
    {
        return new LevelBlueprint
        {
            Layout = shopLayout,
            IsShopLevel = false,
            IsUpgradeLevel = true
        };
    }
}
