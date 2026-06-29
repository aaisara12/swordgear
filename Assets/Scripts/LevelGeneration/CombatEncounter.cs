#nullable enable

using System;

/// <summary>Queued combat spec for the linear run (arena + theme; waves composed at entry).</summary>
[Serializable]
public class CombatEncounter
{
    public int GlobalCombatIndex;
    public int CycleIndex;
    public int IndexInBlock;
    public int EncounterSeed;
    public EncounterTheme Theme;
    public EncounterThemePreview Preview = null!;
    public bool IsFirstCombatInRun;

    public CombatEncounter(
        int globalCombatIndex,
        int cycleIndex,
        int indexInBlock,
        int encounterSeed,
        EncounterTheme theme,
        EncounterThemePreview preview,
        bool isFirstCombatInRun)
    {
        GlobalCombatIndex = globalCombatIndex;
        CycleIndex = cycleIndex;
        IndexInBlock = indexInBlock;
        EncounterSeed = encounterSeed;
        Theme = theme;
        Preview = preview;
        IsFirstCombatInRun = isFirstCombatInRun;
    }
}
