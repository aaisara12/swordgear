#nullable enable

using System;

/// <summary>One step on the linear run rail (combat or upgrade hub).</summary>
[Serializable]
public class RunStep
{
    public RunStepType Type;
    public int StepIndex;
    public CombatEncounter? Combat;
    public bool Completed;

    public RunStep(RunStepType type, int stepIndex, CombatEncounter? combat = null)
    {
        Type = type;
        StepIndex = stepIndex;
        Combat = combat;
    }
}
