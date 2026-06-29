#nullable enable

using System;

// Adapted from Xinshen (henrywangzh) ProceduralGenerationV1.

/// <summary>Settings for single-room interior layout.</summary>
[Serializable]
public class ArenaGraphSettings
{
    public int gridSize = 16;
    public float linearity = 0.4f;
    public int linearityPersistence = 5;
    public float interiorWallChance = 0.35f;
    public int seed;
}
