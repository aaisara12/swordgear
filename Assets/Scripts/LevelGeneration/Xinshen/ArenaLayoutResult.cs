#nullable enable

using UnityEngine;

// Adapted from Xinshen (henrywangzh).

/// <summary>Runtime-built arena root with markers.</summary>
public class ArenaLayoutResult
{
    public GameObject Root = null!;
    public ArenaGraphResult Graph = null!;
    public Element PrimaryElement;
    /// <summary>World-space size of one graph cell (matches authored wall tile scale).</summary>
    public float CellWorldSize = 10f;
}
