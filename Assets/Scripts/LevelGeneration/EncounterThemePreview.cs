#nullable enable

using System;

/// <summary>UI/preview data for an upcoming combat encounter.</summary>
[Serializable]
public class EncounterThemePreview
{
    public EncounterTheme Theme;
    public Element PrimaryElement;
    public Element? SecondaryElement;
    public bool IsCounterNode;
    public int EncounterSeed;

    public EncounterThemePreview(
        EncounterTheme theme,
        Element primary,
        Element? secondary,
        bool isCounter,
        int seed)
    {
        Theme = theme;
        PrimaryElement = primary;
        SecondaryElement = secondary;
        IsCounterNode = isCounter;
        EncounterSeed = seed;
    }
}
