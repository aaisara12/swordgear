#nullable enable

using UnityEngine;

// Adapted from Xinshen (henrywangzh) — builds a runtime arena from graph + optional chunks.

public static class ArenaLayoutGenerator
{
    public static ArenaLayoutResult Generate(
        int encounterSeed,
        int cycleCount,
        Element primaryElement,
        bool openRectangle = false,
        GameObject? visualSourcePrefab = null)
    {
        Debug.Log(
            $"[LevelGen][ArenaLayout] Generate seed={encounterSeed} cycle={cycleCount} " +
            $"primary={primaryElement} openRectangle={openRectangle} visualSource={(visualSourcePrefab != null ? visualSourcePrefab.name : "null")}");

        var settings = new ArenaGraphSettings
        {
            seed = encounterSeed,
            linearity = 0.4f,
            interiorWallChance = 0.30f + cycleCount * 0.02f
        };

        ArenaGraphResult graph = ArenaGraphGenerator.Generate(settings, openRectangle);
        var root = new GameObject($"Arena_gen_{encounterSeed}");

        float cellWorldSize = ArenaTilemapBuilder.BuildRoom(root, graph, primaryElement, visualSourcePrefab);

        PlaceMarkers(root, graph, cellWorldSize);
        PlaceEdgeSpawnPoints(root, graph, cellWorldSize);
        Debug.Log(
            $"[LevelGen][ArenaLayout] Final root='{root.name}' children={root.transform.childCount} " +
            $"cellWorldSize={cellWorldSize} spawnPoints={root.GetComponentsInChildren<EnemySpawnPoint>().Length}");
        return new ArenaLayoutResult
        {
            Root = root,
            Graph = graph,
            PrimaryElement = primaryElement,
            CellWorldSize = cellWorldSize
        };
    }

    public static void ApplyProps(
        GameObject root,
        ArenaGraphResult graph,
        ObstacleCatalog? catalog,
        int seed,
        float cellWorldSize,
        int cycleCount = 0)
    {
        int budget = 3 + cycleCount;
        ArenaChunkPopulator.Populate(root, graph, catalog, seed, cellWorldSize, budget);
    }

    private static void PlaceMarkers(GameObject root, ArenaGraphResult graph, float cellWorldSize)
    {
        var playerGo = new GameObject("PlayerSpawnPoint");
        playerGo.transform.SetParent(root.transform, false);
        playerGo.transform.localPosition = ArenaTilemapBuilder.CellToLocal(
            graph, graph.PlayerSpawn.x, graph.PlayerSpawn.y, cellWorldSize);
        playerGo.AddComponent<PlayerSpawnMarker>();

        var exitGo = new GameObject("ExitSpawnPoint");
        exitGo.transform.SetParent(root.transform, false);
        exitGo.transform.localPosition = ArenaTilemapBuilder.CellToLocal(
            graph, graph.ExitSpawn.x, graph.ExitSpawn.y, cellWorldSize);
        exitGo.AddComponent<ExitSpawnPoint>();

        Debug.Log(
            $"[LevelGen][ArenaLayout] Markers playerLocal={playerGo.transform.localPosition} " +
            $"exitLocal={exitGo.transform.localPosition}");
    }

    private static void PlaceEdgeSpawnPoints(GameObject root, ArenaGraphResult graph, float cellWorldSize)
    {
        int mid = graph.GridSize / 2;

        SpawnLane(root, graph, cellWorldSize, "SpawnN", mid, graph.GridSize - 2, "N");
        SpawnLane(root, graph, cellWorldSize, "SpawnS", mid, 1, "S");
        SpawnLane(root, graph, cellWorldSize, "SpawnE", graph.GridSize - 2, mid, "E");
        SpawnLane(root, graph, cellWorldSize, "SpawnW", 1, mid, "W");
    }

    private static void SpawnLane(
        GameObject root,
        ArenaGraphResult graph,
        float cellWorldSize,
        string name,
        int x,
        int y,
        string lane)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = ArenaTilemapBuilder.CellToLocal(graph, x, y, cellWorldSize);
        var sp = go.AddComponent<EnemySpawnPoint>();
        sp.Lane = lane;
        Debug.Log($"[LevelGen][ArenaLayout] Spawn lane '{lane}' at localPos={go.transform.localPosition}");
    }
}
