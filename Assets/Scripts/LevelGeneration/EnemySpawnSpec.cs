#nullable enable

using System;

[Serializable]
public struct EnemySpawnSpec
{
    public Element Element;
    public EnemyArchetype Archetype;
    public int Count;
    public bool IsElite;

    public EnemySpawnSpec(Element element, EnemyArchetype archetype, int count, bool isElite = false)
    {
        Element = element;
        Archetype = archetype;
        Count = count;
        IsElite = isElite;
    }
}
