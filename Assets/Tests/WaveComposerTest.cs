#nullable enable

using System.Linq;
using NUnit.Framework;
using Shop;

[TestFixture]
public class WaveComposerTest
{
    private static WaveComposerSettings DefaultSettings() => new WaveComposerSettings();

    [Test]
    public void FirstCombat_WavesAreAllPhysical()
    {
        var encounter = MakeEncounter(isFirst: true, theme: EncounterTheme.SingleFocus, Element.Fire);
        var ctx = new EncounterContext(encounter, new PlayerLoadoutSnapshot(), 0, AugmentQualityTier.Low);
        var waves = WaveComposer.Compose(ctx, DefaultSettings());

        Assert.IsTrue(waves.Count >= 2);
        foreach (var wave in waves)
        {
            Assert.IsTrue(wave.Spawns.All(s => s.Element == Element.Physical));
        }
    }

    [Test]
    public void SingleFocus_MajorityPrimaryElement()
    {
        int primaryCount = 0;
        int total = 0;
        for (int seed = 0; seed < 24; seed++)
        {
            var encounter = MakeEncounter(false, EncounterTheme.SingleFocus, Element.Fire, seed);
            var ctx = new EncounterContext(encounter, new PlayerLoadoutSnapshot(), 2, AugmentQualityTier.Low);
            var waves = WaveComposer.Compose(ctx, DefaultSettings());
            primaryCount += waves.SelectMany(w => w.Spawns).Count(s => s.Element == Element.Fire);
            total += waves.SelectMany(w => w.Spawns).Count();
        }

        Assert.GreaterOrEqual(primaryCount / (float)total, 0.55f);
    }

    [Test]
    public void AugmentTier_IncreasesMitigation()
    {
        Assert.Greater(WaveComposer.GetMatchupMitigation(AugmentQualityTier.High),
            WaveComposer.GetMatchupMitigation(AugmentQualityTier.Low));
        Assert.AreEqual(0.75f, WaveComposer.GetMatchupMitigation(AugmentQualityTier.Elite), 0.001f);
    }

    private static CombatEncounter MakeEncounter(
        bool isFirst,
        EncounterTheme theme,
        Element primary,
        int seed = 12345)
    {
        var preview = new EncounterThemePreview(theme, primary, null, theme == EncounterTheme.CounterBuild, seed);
        return new CombatEncounter(1, 1, 0, seed, theme, preview, isFirst);
    }
}
