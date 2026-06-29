#nullable enable

using UnityEngine;

/// <summary>Places static pillars and destructible crates into generated arenas.</summary>
public static class ArenaComposer
{
    public static void Populate(GameObject arenaRoot, ArenaGraphResult graph, ObstacleCatalog? catalog, int seed, float cellWorldSize = 10f)
    {
        ArenaChunkPopulator.Populate(arenaRoot, graph, catalog, seed, cellWorldSize);
    }
}
