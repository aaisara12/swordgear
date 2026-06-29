#nullable enable

using System.Collections.Generic;
using UnityEngine;

// Adapted from Xinshen (henrywangzh) RoomPopulator — 2D chunk/prop placement by difficulty budget.

public static class ArenaChunkPopulator
{
    public static void Populate(
        GameObject arenaRoot,
        ArenaGraphResult graph,
        ObstacleCatalog? catalog,
        int seed,
        float cellWorldSize,
        int difficultyBudget = 4)
    {
        if (catalog == null || catalog.Entries.Count == 0)
        {
            Debug.Log("[LevelGen][Props] No obstacle catalog entries available; skipping prop population.");
            return;
        }

        Debug.Log(
            $"[LevelGen][Props] Populate root='{arenaRoot.name}' budget={difficultyBudget} " +
            $"entries={catalog.Entries.Count} seed={seed}");

        var rng = new System.Random(seed ^ 0xC0FFEE);
        var zones = arenaRoot.GetComponentsInChildren<PropSpawnZone>();
        if (zones.Length > 0)
        {
            Debug.Log($"[LevelGen][Props] Using authored PropSpawnZone markers count={zones.Length}");
            int budget = difficultyBudget;
            foreach (PropSpawnZone zone in zones)
            {
                if (budget <= 0) break;
                int placed = PlaceInZone(arenaRoot.transform, zone, catalog, rng, budget);
                budget -= placed;
            }
            return;
        }

        Debug.Log("[LevelGen][Props] No authored PropSpawnZone markers found; using interior cell scatter.");
        PlaceInteriorProps(arenaRoot.transform, graph, catalog, rng, cellWorldSize, difficultyBudget);
    }

    private static int PlaceInZone(
        Transform parent,
        PropSpawnZone zone,
        ObstacleCatalog catalog,
        System.Random rng,
        int budget)
    {
        int max = Mathf.Min(zone.MaxProps, budget);
        int count = rng.Next(1, max + 1);
        int placed = 0;
        for (int i = 0; i < count; i++)
        {
            ObstacleCatalog.Entry entry = catalog.Entries[rng.Next(catalog.Entries.Count)];
            if (entry.Prefab == null) continue;
            var go = Object.Instantiate(entry.Prefab, zone.transform.position, Quaternion.identity, parent);
            go.transform.position += (Vector3)((Vector2)Random.insideUnitCircle * 0.5f);
            bool visible = go.GetComponentInChildren<Renderer>() != null;
            Debug.Log(
                $"[LevelGen][Props] Zone '{zone.name}' placed '{go.name}' visibleRenderer={visible} " +
                $"destructible={entry.Destructible}");
            placed++;
        }
        return placed;
    }

    private static void PlaceInteriorProps(
        Transform parent,
        ArenaGraphResult graph,
        ObstacleCatalog catalog,
        System.Random rng,
        float cellWorldSize,
        int difficultyBudget)
    {
        int size = graph.GridSize;
        int placed = 0;
        int attempts = 0;
        var usedCells = new HashSet<(int x, int y)>();

        while (placed < difficultyBudget && attempts < difficultyBudget * 12)
        {
            attempts++;
            int x = rng.Next(2, size - 2);
            int y = rng.Next(2, size - 2);
            if (graph.Walls[x, y] || usedCells.Contains((x, y))) continue;

            ObstacleCatalog.Entry entry = catalog.Entries[rng.Next(catalog.Entries.Count)];
            if (entry.Prefab == null) continue;

            Vector3 localPos = ArenaTilemapBuilder.CellToLocal(graph, x, y, cellWorldSize);
            var go = Object.Instantiate(entry.Prefab, parent);
            go.transform.localPosition = localPos;
            bool visible = go.GetComponentInChildren<Renderer>() != null;
            Debug.Log(
                $"[LevelGen][Props] Interior placed '{go.name}' at cell=({x},{y}) visibleRenderer={visible} " +
                $"destructible={entry.Destructible}");
            usedCells.Add((x, y));
            placed++;
        }
    }
}
