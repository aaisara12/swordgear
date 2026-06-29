#nullable enable

using NUnit.Framework;

/// <summary>Tests linear run queue promotion without Unity play mode.</summary>
[TestFixture]
public class RunQueuePromotionTest
{
    [Test]
    public void AfterUpgrade_LeavingPreviewPromotesSameEncounters()
    {
        var run = new LinearRunState { RunSeed = 100 };
        int global = 0;
        int step = 0;
        run.AppendBlock(LinearRunGenerator.GenerateBlock(0, ref global, ref step, run.RunSeed));

        int previewGlobal = global;
        run.PreviewBlock.AddRange(LinearRunGenerator.GeneratePreviewBlock(1, ref previewGlobal, run.RunSeed));

        int promoteStep = step;
        var nextBlock = LinearRunGenerator.BlockFromEncounters(run.PreviewBlock, ref promoteStep);
        run.AppendBlock(nextBlock);

        Assert.AreEqual(8, run.Steps.Count);
        Assert.AreEqual(
            run.PreviewBlock[0].EncounterSeed,
            run.Steps[4].Combat!.EncounterSeed);
        Assert.AreEqual(RunStepType.Upgrade, run.Steps[7].Type);
    }

    [Test]
    public void PreviewBlock_UsesSequentialGlobalCombatIndices()
    {
        int global = 3;
        int seed = 55;
        var preview = LinearRunGenerator.GeneratePreviewBlock(1, ref global, seed);
        Assert.AreEqual(3, preview.Count);
        Assert.AreEqual(3, preview[0].GlobalCombatIndex);
        Assert.AreEqual(4, preview[1].GlobalCombatIndex);
        Assert.AreEqual(5, preview[2].GlobalCombatIndex);
        Assert.AreEqual(6, global);
    }
}
