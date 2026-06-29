#nullable enable

using UnityEngine;
using UnityEngine.Tilemaps;

// Adapted from Xinshen (henrywangzh) — graph to 2D tilemap walls.

public static class ArenaTilemapBuilder
{
    private const float DefaultCellWorldSize = 10f;

    public static float BuildRoom(
        GameObject root,
        ArenaGraphResult graph,
        Element primaryElement,
        GameObject? visualSourcePrefab = null)
    {
        VisualStyle style = ResolveVisualStyle(visualSourcePrefab, primaryElement);
        float cellWorldSize = style.CellWorldSize;

        Debug.Log(
            $"[LevelGen][Tilemap] Building procedural tilemap room for '{root.name}' " +
            $"primary={primaryElement} grid={graph.GridSize}x{graph.GridSize} " +
            $"cellWorldSize={cellWorldSize} " +
            $"spriteSource={(visualSourcePrefab != null ? visualSourcePrefab.name : "generated")}. " +
            "Walls only — no painted floor tilemap.");

        var gridGo = new GameObject("Grid");
        gridGo.transform.SetParent(root.transform, false);
        var grid = gridGo.AddComponent<Grid>();
        grid.cellSize = new Vector3(cellWorldSize, cellWorldSize, 1f);

        var wallGo = new GameObject("Walls");
        wallGo.transform.SetParent(gridGo.transform, false);
        var wallMap = wallGo.AddComponent<Tilemap>();
        var wallRenderer = wallGo.AddComponent<TilemapRenderer>();
        wallRenderer.sortingOrder = 1;
        wallRenderer.material = style.Material;
        wallGo.AddComponent<TilemapCollider2D>();

        Color wallColor = style.WallColor;

        int size = graph.GridSize;
        int wallTiles = 0;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (!graph.Walls[x, y]) continue;

                var pos = new Vector3Int(x, y, 0);
                wallMap.SetTile(pos, CreateWallTile(style.Sprite, wallColor));
                wallTiles++;
            }
        }

        wallGo.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
        Debug.Log($"[LevelGen][Tilemap] Built wallTiles={wallTiles} (no floor tiles)");
        return cellWorldSize;
    }

    public static Vector3 CellToLocal(ArenaGraphResult graph, int x, int y, float cellWorldSize = DefaultCellWorldSize)
    {
        float ox = graph.GridSize * cellWorldSize * 0.5f - cellWorldSize * 0.5f;
        return new Vector3(x * cellWorldSize - ox, y * cellWorldSize - ox, 0f);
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
        public float CellWorldSize = DefaultCellWorldSize;
    }

    private static VisualStyle ResolveVisualStyle(GameObject? visualSourcePrefab, Element primaryElement)
    {
        var style = new VisualStyle
        {
            WallColor = ElementWallColor(primaryElement),
            CellWorldSize = DefaultCellWorldSize
        };

        if (visualSourcePrefab != null)
        {
            GameObject temp = Object.Instantiate(visualSourcePrefab);
            try
            {
                Grid? grid = temp.GetComponentInChildren<Grid>();
                if (grid != null)
                {
                    float gridCell = grid.cellSize.x * Mathf.Abs(grid.transform.lossyScale.x);
                    style.CellWorldSize = Mathf.Max(style.CellWorldSize, gridCell);
                }

                SpriteRenderer[] renderers = temp.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (SpriteRenderer renderer in renderers)
                {
                    if (renderer.sprite == null) continue;
                    if (!renderer.gameObject.name.StartsWith("Wall")) continue;

                    style.Sprite = renderer.sprite;
                    style.Material = renderer.sharedMaterial;
                    style.WallColor = renderer.color;
                    style.CellWorldSize = Mathf.Max(style.CellWorldSize, renderer.transform.lossyScale.x);
                    Debug.Log(
                        $"[LevelGen][Tilemap] Using authored wall sprite from '{renderer.gameObject.name}' " +
                        $"cellWorldSize={style.CellWorldSize}.");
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

    private static Color ElementWallColor(Element el) => el switch
    {
        Element.Fire => new Color(0.55f, 0.25f, 0.15f),
        Element.Ice => new Color(0.25f, 0.40f, 0.55f),
        Element.Lightning => new Color(0.45f, 0.40f, 0.15f),
        _ => new Color(0.35f, 0.35f, 0.38f)
    };
}
