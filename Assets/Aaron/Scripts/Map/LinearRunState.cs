#nullable enable

using System;
using System.Collections.Generic;

/// <summary>Linear infinite run state: Combat×3 → Upgrade → repeat.</summary>
public class LinearRunState
{
    public const int CombatsPerBlock = 3;

    public List<RunStep> Steps { get; } = new List<RunStep>();
    public int CurrentStepIndex { get; set; } = -1;
    public int CycleCount { get; private set; }
    public int TotalCombatsCleared { get; private set; }
    public int RunSeed { get; set; }

    /// <summary>Next block preview (3 combats) generated during Upgrade.</summary>
    public List<CombatEncounter> PreviewBlock { get; } = new List<CombatEncounter>();

    public RunStep? CurrentStep =>
        CurrentStepIndex >= 0 && CurrentStepIndex < Steps.Count ? Steps[CurrentStepIndex] : null;

    public CombatEncounter? CurrentCombat =>
        CurrentStep?.Type == RunStepType.Combat ? CurrentStep.Combat : null;

    public bool IsUpgradeStep => CurrentStep?.Type == RunStepType.Upgrade;

    public void AppendBlock(IReadOnlyList<RunStep> blockSteps)
    {
        Steps.AddRange(blockSteps);
    }

    public void AdvanceStep()
    {
        RunStep? leaving = CurrentStep;
        if (leaving != null)
        {
            leaving.Completed = true;
        }

        CurrentStepIndex++;

        if (leaving?.Type == RunStepType.Upgrade)
        {
            CycleCount++;
        }
        else if (leaving?.Type == RunStepType.Combat)
        {
            TotalCombatsCleared++;
        }
    }

    public void SetPositionToNextAfterMap()
    {
        // Step index advances in RunManager.OnMapInterstitialComplete before scene load.
    }
}
