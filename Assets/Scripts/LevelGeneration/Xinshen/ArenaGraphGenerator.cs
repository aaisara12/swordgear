#nullable enable

// Adapted from Xinshen (henrywangzh) ProceduralGenerationV1 — interior DFS/BFS carve for 2D arenas.

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Wall/floor grid for one combat arena.</summary>
public class ArenaGraphResult
{
    public bool[,] Walls = null!;
    public int GridSize;
    public (int x, int y) PlayerSpawn;
    public (int x, int y) ExitSpawn;
}

public static class ArenaGraphGenerator
{
    private const int North = 0, East = 1, South = 2, West = 3;

    public static ArenaGraphResult Generate(ArenaGraphSettings settings, bool openRectangle = false)
    {
        int size = Math.Max(8, settings.gridSize);
        var walls = new bool[size, size];
        var rng = new System.Random(settings.seed);

        Debug.Log(
            $"[LevelGen][ArenaGraph] Generate seed={settings.seed} size={size} " +
            $"linearity={settings.linearity:0.00} persistence={settings.linearityPersistence} " +
            $"wallChance={settings.interiorWallChance:0.00} openRectangle={openRectangle}");

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isBorder = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                walls[x, y] = isBorder;
            }
        }

        if (!openRectangle)
        {
            CarveInterior(settings, walls, size, rng);
        }

        var playerSpawn = (1, size / 2);
        var exitSpawn = (size - 2, size / 2);
        int wallCount = 0;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (walls[x, y]) wallCount++;
            }
        }

        Debug.Log(
            $"[LevelGen][ArenaGraph] Result walls={wallCount} floors={(size * size) - wallCount} " +
            $"player=({playerSpawn.Item1},{playerSpawn.Item2}) exit=({exitSpawn.Item1},{exitSpawn.Item2})");

        return new ArenaGraphResult
        {
            Walls = walls,
            GridSize = size,
            PlayerSpawn = playerSpawn,
            ExitSpawn = exitSpawn
        };
    }

    private static void CarveInterior(ArenaGraphSettings settings, bool[,] walls, int size, System.Random rng)
    {
        var visited = new bool[size, size];
        var frontier = new List<(int x, int y)>();
        int startX = 1 + rng.Next(size - 2);
        int startY = 1 + rng.Next(size - 2);
        frontier.Add((startX, startY));
        visited[startX, startY] = true;

        int persistence = settings.linearityPersistence;
        bool useDfs = rng.NextDouble() < settings.linearity;

        while (frontier.Count > 0)
        {
            int idx = useDfs ? frontier.Count - 1 : 0;
            var (cx, cy) = frontier[idx];
            frontier.RemoveAt(idx);

            for (int attempt = 0; attempt < 4; attempt++)
            {
                int dir = rng.Next(4);
                int nx = cx + DirX(dir);
                int ny = cy + DirY(dir);
                if (nx <= 0 || ny <= 0 || nx >= size - 1 || ny >= size - 1) continue;
                if (visited[nx, ny]) continue;
                if (rng.NextDouble() > settings.interiorWallChance) continue;

                walls[nx, ny] = true;
                visited[nx, ny] = true;
                frontier.Add((nx, ny));
            }

            persistence--;
            if (persistence <= 0)
            {
                useDfs = rng.NextDouble() < settings.linearity;
                persistence = settings.linearityPersistence;
            }
        }
    }

    private static int DirX(int dir) => dir switch { East => 1, West => -1, _ => 0 };
    private static int DirY(int dir) => dir switch { South => 1, North => -1, _ => 0 };
}
