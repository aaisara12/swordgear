#nullable enable

using UnityEngine;
using UnityEngine.Tilemaps;

// Adapted from Xinshen (henrywangzh) — graph to 2D tilemap walls/floor.

public static class ArenaTilemapBuilder
{
    private const float CellSize = 1f;

    public static void BuildRoom(
        GameObject root,
        ArenaGraphResult graph,
        Element primaryElement,
        GameObject? visualSourcePrefab = null)
    {
        VisualStyle style = ResolveVisualStyle(visualSourcePrefab, primaryElement);

        Debug.Log(
            $"[LevelGen][Tilemap] Building procedural tilemap room for '{root.name}' " +
            $"primary={primaryElement} grid={graph.GridSize}x{graph.GridSize} " +
            $"spriteSource={(visualSourcePrefab != null ? visualSourcePrefab.name : "generated")}. " +
            "This path uses authored wall visuals on generated tile/collider layout.");

        var gridGo = new GameObject("Grid");
        gridGo.transform.SetParent(root.transform, false);
        var grid = gridGo.AddComponent<Grid>();
        grid.cellSize = new Vector3(CellSize, CellSize, 1f);

        var floorGo = new GameObject("Floor");
        floorGo.transform.SetParent(gridGo.transform, false);
        var floorMap = floorGo.AddComponent<Tilemap>();
        floorGo.AddComponent<TilemapRenderer>().sortingOrder = 0;

        var wallGo = new GameObject("Walls");
        wallGo.transform.SetParent(gridGo.transform, false);
        var wallMap = wallGo.AddComponent<Tilemap>();
        var wallRenderer = wallGo.AddComponent<TilemapRenderer>();
        wallRenderer.sortingOrder = 1;
        wallRenderer.material = style.Material;
        var wallCollider = wallGo.AddComponent<TilemapCollider2D>();

        Color floorColor = ElementFloorColor(primaryElement);
        Color wallColor = style.WallColor;

        int size = graph.GridSize;
        int wallTiles = 0;
        int floorTiles = 0;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var pos = new Vector3Int(x, y, 0);
                if (graph.Walls[x, y])
                {
                    wallMap.SetTile(pos, CreateWallTile(style.Sprite, wallColor));
                    wallTiles++;
                }
                else
                {
                    floorMap.SetTile(pos, CreateColoredTile(floorColor));
                    floorTiles++;
                }
            }
        }

        wallCollider.ProcessTilemapChanges();
        Debug.Log($"[LevelGen][Tilemap] Built floorTiles={floorTiles} wallTiles={wallTiles}");
    }

    public static Vector3 CellToLocal(ArenaGraphResult graph, int x, int y)
    {
        float ox = graph.GridSize * CellSize * 0.5f - CellSize * 0.5f;
        return new Vector3(x * CellSize - ox, y * CellSize - ox, 0f);
    }

    private static Tile CreateColoredTile(Color color)
    {
        var tile = ScriptableObject.CreateInstance<Tile>();
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        tile.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return tile;
    }

    private static Tile CreateWallTile(Sprite sprite, Color color)
    {
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.color = color;
        return tile;
    }

    private sealed class VisualStyle
    {
        public Sprite Sprite = null!;
        public Material? Material;
        public Color WallColor;
    }

    private static VisualStyle ResolveVisualStyle(GameObject? visualSourcePrefab, Element primaryElement)
    {
        var style = new VisualStyle
        {
            WallColor = ElementWallColor(primaryElement)
        };

        if (visualSourcePrefab != null)
        {
            GameObject temp = Object.Instantiate(visualSourcePrefab);
            try
            {
                SpriteRenderer[] renderers = temp.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (SpriteRenderer renderer in renderers)
                {
                    if (renderer.sprite == null) continue;
                    if (!renderer.gameObject.name.StartsWith("Wall")) continue;

                    style.Sprite = renderer.sprite;
                    style.Material = renderer.sharedMaterial;
                    style.WallColor = renderer.color;
                    Debug.Log($"[LevelGen][Tilemap] Using authored wall sprite from '{renderer.gameObject.name}'.");
                    return style;
                }
            }
            finally
            {
                Object.DestroyImmediate(temp);
            }
        }

        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        style.Sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        Debug.LogWarning("[LevelGen][Tilemap] No authored wall sprite found; using generated fallback sprite.");
        return style;
    }

    private static Color ElementFloorColor(Element el) => el switch
    {
        Element.Fire => new Color(0.35f, 0.18f, 0.12f),
        Element.Ice => new Color(0.15f, 0.22f, 0.35f),
        Element.Lightning => new Color(0.25f, 0.22f, 0.12f),
        _ => new Color(0.22f, 0.22f, 0.24f)
    };

    private static Color ElementWallColor(Element el) => el switch
    {
        Element.Fire => new Color(0.55f, 0.25f, 0.15f),
        Element.Ice => new Color(0.25f, 0.40f, 0.55f),
        Element.Lightning => new Color(0.45f, 0.40f, 0.15f),
        _ => new Color(0.35f, 0.35f, 0.38f)
    };
}
