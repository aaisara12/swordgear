#nullable enable

using NUnit.Framework;

[TestFixture]
public class EncounterThemeTest
{
    [Test]
    public void FirstCombat_IsPhysicalSingleFocus()
    {
        var (theme, preview) = EncounterThemeRoller.Roll(0, 0, 0, 42, null);
        Assert.AreEqual(EncounterTheme.SingleFocus, theme);
        Assert.AreEqual(Element.Physical, preview.PrimaryElement);
    }

    [Test]
    public void CycleZero_Block_DoesNotUseFullMix()
    {
        for (int i = 0; i < 20; i++)
        {
            var (theme, _) = EncounterThemeRoller.Roll(0, 1, i + 1, 1000 + i, null);
            Assert.AreNotEqual(EncounterTheme.FullMix, theme);
        }
    }

    [Test]
    public void CounterElement_FireCounterIsLightning()
    {
        Assert.AreEqual(Element.Lightning, Element.Fire.GetCounterTo());
        Assert.AreEqual(Element.Fire, Element.Ice.GetCounterTo());
        Assert.AreEqual(Element.Ice, Element.Lightning.GetCounterTo());
    }

    [Test]
    public void LinearBlock_HasThreeCombatsPlusUpgrade()
    {
        int global = 0;
        int step = 0;
        var block = LinearRunGenerator.GenerateBlock(0, ref global, ref step, 7);
        Assert.AreEqual(4, block.Count);
        Assert.AreEqual(RunStepType.Combat, block[0].Type);
        Assert.AreEqual(RunStepType.Combat, block[1].Type);
        Assert.AreEqual(RunStepType.Combat, block[2].Type);
        Assert.AreEqual(RunStepType.Upgrade, block[3].Type);
        Assert.AreEqual(3, global);
    }
}
