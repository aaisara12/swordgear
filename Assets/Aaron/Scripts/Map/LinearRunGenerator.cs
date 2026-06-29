#nullable enable

using System;
using System.Collections.Generic;

/// <summary>Generates linear Combat×3 + Upgrade blocks (replaces branching MapGenerator).</summary>
public static class LinearRunGenerator
{
    public static List<RunStep> GenerateBlock(
        int cycleIndex,
        ref int globalCombatIndex,
        ref int nextStepIndex,
        int runSeed,
        PlayerLoadoutSnapshot? loadoutForCounter = null)
    {
        var steps = new List<RunStep>();
        var rng = new Random(runSeed + cycleIndex * 7919);

        for (int i = 0; i < LinearRunState.CombatsPerBlock; i++)
        {
            int encounterSeed = rng.Next();
            var (theme, preview) = EncounterThemeRoller.Roll(
                cycleIndex,
                i,
                globalCombatIndex,
                encounterSeed,
                loadoutForCounter);

            bool isFirst = globalCombatIndex == 0;
            var encounter = new CombatEncounter(
                globalCombatIndex,
                cycleIndex,
                i,
                encounterSeed,
                theme,
                preview,
                isFirst);

            steps.Add(new RunStep(RunStepType.Combat, nextStepIndex++, encounter));
            globalCombatIndex++;
        }

        steps.Add(new RunStep(RunStepType.Upgrade, nextStepIndex++));
        return steps;
    }

    public static List<CombatEncounter> GeneratePreviewBlock(
        int cycleIndex,
        ref int globalCombatIndex,
        int runSeed,
        PlayerLoadoutSnapshot? loadoutForCounter = null)
    {
        var previews = new List<CombatEncounter>();
        var rng = new Random(runSeed + cycleIndex * 7919 + 1337);

        for (int i = 0; i < LinearRunState.CombatsPerBlock; i++)
        {
            int encounterSeed = rng.Next();
            var (theme, preview) = EncounterThemeRoller.Roll(
                cycleIndex,
                i,
                globalCombatIndex,
                encounterSeed,
                loadoutForCounter);

            previews.Add(new CombatEncounter(
                globalCombatIndex,
                cycleIndex,
                i,
                encounterSeed,
                theme,
                preview,
                false));
            globalCombatIndex++;
        }

        return previews;
    }

    /// <summary>Turns pre-generated preview combats into the next playable block (3 combat + upgrade).</summary>
    public static List<RunStep> BlockFromEncounters(
        IReadOnlyList<CombatEncounter> encounters,
        ref int nextStepIndex)
    {
        var steps = new List<RunStep>();
        int count = Math.Min(encounters.Count, LinearRunState.CombatsPerBlock);
        for (int i = 0; i < count; i++)
        {
            steps.Add(new RunStep(RunStepType.Combat, nextStepIndex++, encounters[i]));
        }

        steps.Add(new RunStep(RunStepType.Upgrade, nextStepIndex++));
        return steps;
    }
}
