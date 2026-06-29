#nullable enable

using System.Collections.Generic;
using NUnit.Framework;

[TestFixture]
public class LinearRunPreviewTest
{
    [Test]
    public void PreviewBlock_PromotedToNextPlayableBlock()
    {
        var run = new LinearRunState { RunSeed = 99 };
        int global = 0;
        int step = 0;
        run.AppendBlock(LinearRunGenerator.GenerateBlock(0, ref global, ref step, run.RunSeed));

        var previews = LinearRunGenerator.GeneratePreviewBlock(1, ref global, run.RunSeed);
        run.PreviewBlock.AddRange(previews);

        int nextStep = step;
        var promoted = LinearRunGenerator.BlockFromEncounters(run.PreviewBlock, ref nextStep);
        run.AppendBlock(promoted);
        run.PreviewBlock.Clear();

        Assert.AreEqual(8, run.Steps.Count);
        Assert.AreEqual(RunStepType.Upgrade, run.Steps[3].Type);
        Assert.AreEqual(RunStepType.Combat, run.Steps[4].Type);
        Assert.AreEqual(RunStepType.Combat, run.Steps[5].Type);
        Assert.AreEqual(RunStepType.Combat, run.Steps[6].Type);
        Assert.AreEqual(RunStepType.Upgrade, run.Steps[7].Type);
        Assert.AreEqual(3, run.Steps[4].Combat!.GlobalCombatIndex);
        Assert.AreEqual(5, run.Steps[6].Combat!.GlobalCombatIndex);
    }

    [Test]
    public void PreviewAndGeneratedBlock_UseSameEncountersWhenPromoted()
    {
        int global = 0;
        int step = 0;
        LinearRunGenerator.GenerateBlock(0, ref global, ref step, 42);

        int previewGlobal = global;
        var previews = LinearRunGenerator.GeneratePreviewBlock(1, ref previewGlobal, 42);
        int promoteStep = step;
        var block = LinearRunGenerator.BlockFromEncounters(previews, ref promoteStep);

        Assert.AreEqual(previews[0].EncounterSeed, block[0].Combat!.EncounterSeed);
        Assert.AreEqual(previews[0].GlobalCombatIndex, block[0].Combat!.GlobalCombatIndex);
        Assert.AreEqual(previews[1].Theme, block[1].Combat!.Theme);
        Assert.AreEqual(RunStepType.Upgrade, block[3].Type);
    }
}
