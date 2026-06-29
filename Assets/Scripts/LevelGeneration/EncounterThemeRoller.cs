#nullable enable

using System;
using System.Collections.Generic;

/// <summary>Rolls encounter themes using cycle-based weights.</summary>
public static class EncounterThemeRoller
{
    public static (EncounterTheme theme, EncounterThemePreview preview) Roll(
        int cycleIndex,
        int indexInBlock,
        int globalCombatIndex,
        int encounterSeed,
        PlayerLoadoutSnapshot? loadoutForCounter)
    {
        var rng = new Random(encounterSeed);

        if (globalCombatIndex == 0)
        {
            var preview = new EncounterThemePreview(
                EncounterTheme.SingleFocus,
                Element.Physical,
                null,
                false,
                encounterSeed);
            return (EncounterTheme.SingleFocus, preview);
        }

        EncounterTheme theme = PickTheme(cycleIndex, indexInBlock, rng);
        Element primary = PickPrimaryElement(theme, loadoutForCounter, rng);
        Element? secondary = theme == EncounterTheme.DualMix
            ? PickSecondaryElement(primary, rng)
            : null;
        bool isCounter = theme == EncounterTheme.CounterBuild;

        var themePreview = new EncounterThemePreview(theme, primary, secondary, isCounter, encounterSeed);
        return (theme, themePreview);
    }

    private static EncounterTheme PickTheme(int cycleIndex, int indexInBlock, Random rng)
    {
        if (cycleIndex == 0 && indexInBlock < 3)
        {
            float roll = (float)rng.NextDouble();
            if (roll < 0.55f) return EncounterTheme.DualMix;
            if (roll < 0.90f) return EncounterTheme.SingleFocus;
            return EncounterTheme.CounterBuild;
        }

        float wSingle = 0.15f;
        float wDual = 0.40f;
        float wFull = cycleIndex >= 2 ? 0.40f : 0.30f;
        float wCounter = cycleIndex >= 2 ? 0.15f : 0.10f;

        float total = wSingle + wDual + wFull + wCounter;
        float r = (float)rng.NextDouble() * total;
        if (r < wSingle) return EncounterTheme.SingleFocus;
        r -= wSingle;
        if (r < wDual) return EncounterTheme.DualMix;
        r -= wDual;
        if (r < wFull) return EncounterTheme.FullMix;
        return EncounterTheme.CounterBuild;
    }

    private static Element PickPrimaryElement(
        EncounterTheme theme,
        PlayerLoadoutSnapshot? loadout,
        Random rng)
    {
        if (theme == EncounterTheme.CounterBuild && loadout != null)
        {
            return loadout.DominantElement.GetCounterTo();
        }

        var pool = new List<Element> { Element.Fire, Element.Ice, Element.Lightning };
        return pool[rng.Next(pool.Count)];
    }

    private static Element PickSecondaryElement(Element primary, Random rng)
    {
        var pool = new List<Element> { Element.Fire, Element.Ice, Element.Lightning };
        pool.Remove(primary);
        return pool[rng.Next(pool.Count)];
    }
}
