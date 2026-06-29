#nullable enable

using NUnit.Framework;

[TestFixture]
public class ArenaGraphGeneratorTest
{
    [Test]
    public void OpenRectangle_HasNoInteriorWalls()
    {
        var settings = new ArenaGraphSettings { seed = 42, gridSize = 16 };
        ArenaGraphResult graph = ArenaGraphGenerator.Generate(settings, openRectangle: true);

        for (int y = 1; y < graph.GridSize - 1; y++)
        {
            for (int x = 1; x < graph.GridSize - 1; x++)
            {
                Assert.IsFalse(graph.Walls[x, y], $"Interior wall at ({x},{y})");
            }
        }
    }

    [Test]
    public void CarvedRoom_HasBorderWalls()
    {
        var settings = new ArenaGraphSettings { seed = 7, gridSize = 16, interiorWallChance = 0.9f };
        ArenaGraphResult graph = ArenaGraphGenerator.Generate(settings, openRectangle: false);
        int size = graph.GridSize;

        for (int x = 0; x < size; x++)
        {
            Assert.IsTrue(graph.Walls[x, 0]);
            Assert.IsTrue(graph.Walls[x, size - 1]);
        }
        for (int y = 0; y < size; y++)
        {
            Assert.IsTrue(graph.Walls[0, y]);
            Assert.IsTrue(graph.Walls[size - 1, y]);
        }
    }

    [Test]
    public void PlayerAndExit_OnOppositeSides()
    {
        var settings = new ArenaGraphSettings { seed = 99 };
        ArenaGraphResult graph = ArenaGraphGenerator.Generate(settings);
        Assert.Less(graph.PlayerSpawn.x, graph.ExitSpawn.x);
    }
}
