#nullable enable

using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

[TestFixture]
public class ArenaLayoutGeneratorTest
{
    [Test]
    public void Generate_WithoutFallback_CreatesTilemapArenaAndMarkers()
    {
        ArenaLayoutResult result = ArenaLayoutGenerator.Generate(
            encounterSeed: 123,
            cycleCount: 1,
            primaryElement: Element.Fire,
            openRectangle: false,
            visualSourcePrefab: null);

        try
        {
            Assert.NotNull(result.Root);
            Assert.NotNull(result.Root.GetComponentInChildren<Grid>());
            Assert.NotNull(result.Root.GetComponentInChildren<Tilemap>());
            Assert.NotNull(result.Root.GetComponentInChildren<PlayerSpawnMarker>());
            Assert.NotNull(result.Root.GetComponentInChildren<ExitSpawnPoint>());
            Assert.GreaterOrEqual(result.Root.GetComponentsInChildren<EnemySpawnPoint>().Length, 4);
        }
        finally
        {
            Object.DestroyImmediate(result.Root);
        }
    }

    [Test]
    public void Generate_OpenRectangle_StillCreatesProceduralRoot()
    {
        ArenaLayoutResult result = ArenaLayoutGenerator.Generate(
            encounterSeed: 99,
            cycleCount: 0,
            primaryElement: Element.Physical,
            openRectangle: true,
            visualSourcePrefab: null);

        try
        {
            Assert.AreEqual($"Arena_gen_{99}", result.Root.name);
            Assert.NotNull(result.Root.GetComponentInChildren<PlayerSpawnMarker>());
            Assert.NotNull(result.Root.GetComponentInChildren<ExitSpawnPoint>());
        }
        finally
        {
            Object.DestroyImmediate(result.Root);
        }
    }
}
