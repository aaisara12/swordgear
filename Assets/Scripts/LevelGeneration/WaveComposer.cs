#nullable enable

using System;
using System.Collections.Generic;
using Shop;

/// <summary>Builds runtime wave lists from encounter theme and player loadout.</summary>
public static class WaveComposer
{
    public static List<WaveSpec> Compose(EncounterContext ctx, WaveComposerSettings settings)
    {
        var waves = new List<WaveSpec>();
        int waveCount = Math.Min(settings.maxWaves,
            settings.minWaves + ctx.CycleCount / 2);
        waveCount = Math.Clamp(waveCount, settings.minWaves, settings.maxWaves);

        float hpMult = 1f + ctx.CycleCount * settings.hpPerCycleMultiplier;
        var elementWeights = BuildElementWeights(ctx);
        EncounterTheme theme = ctx.Encounter.Preview.Theme;

        var rng = new Random(ctx.Encounter.EncounterSeed ^ 0x5A5A);

        for (int w = 0; w < waveCount; w++)
        {
            var wave = new WaveSpec
            {
                DelayBeforeSpawn = w == 0 ? 0.5f : settings.waveDelaySeconds,
                HpMultiplier = hpMult
            };

            int enemyCount = settings.baseEnemiesPerWave + ctx.CycleCount * settings.enemiesPerCycleBonus;
            bool meleeHeavy = w == 0;

            for (int i = 0; i < enemyCount; i++)
            {
                Element el = SampleElement(elementWeights, rng);
                if (ctx.Encounter.IsFirstCombatInRun)
                {
                    el = Element.Physical;
                }
                else if (theme != EncounterTheme.SingleFocus
                         && theme != EncounterTheme.CounterBuild
                         && rng.NextDouble() < settings.physicalFodderRatio)
                {
                    el = Element.Physical;
                }

                var archetype = meleeHeavy && rng.NextDouble() < 0.75
                    ? EnemyArchetype.Melee
                    : (rng.NextDouble() < 0.55 ? EnemyArchetype.Melee : EnemyArchetype.Ranged);

                bool isElite = rng.NextDouble() < settings.eliteChancePerCycle * (ctx.CycleCount + 1);
                wave.Spawns.Add(new EnemySpawnSpec(el, archetype, 1, isElite));
            }

            waves.Add(wave);
        }

        return waves;
    }

    private static Dictionary<Element, float> BuildElementWeights(EncounterContext ctx)
    {
        var weights = new Dictionary<Element, float>();
        EncounterThemePreview p = ctx.Encounter.Preview;
        EncounterTheme theme = p.Theme;

        switch (theme)
        {
            case EncounterTheme.SingleFocus:
                weights[p.PrimaryElement] = 0.65f;
                weights[Element.Physical] = 0.35f;
                break;
            case EncounterTheme.DualMix:
                weights[p.PrimaryElement] = 0.45f;
                if (p.SecondaryElement.HasValue)
                    weights[p.SecondaryElement.Value] = 0.35f;
                weights[Element.Physical] = 0.20f;
                break;
            case EncounterTheme.CounterBuild:
                weights[p.PrimaryElement] = 0.65f;
                weights[Element.Physical] = 0.20f;
                weights[Element.Fire] = 0.05f;
                weights[Element.Ice] = 0.05f;
                weights[Element.Lightning] = 0.05f;
                break;
            default:
                foreach (Element el in ctx.Loadout.UnlockedElements)
                    weights[el] = 1f;
                weights[Element.Fire] = weights.GetValueOrDefault(Element.Fire) + 1f;
                weights[Element.Ice] = weights.GetValueOrDefault(Element.Ice) + 1f;
                weights[Element.Lightning] = weights.GetValueOrDefault(Element.Lightning) + 1f;
                weights[Element.Physical] = 0.25f;
                break;
        }

        return weights;
    }

    private static Element SampleElement(Dictionary<Element, float> weights, Random rng)
    {
        float total = 0f;
        foreach (float w in weights.Values) total += w;
        float roll = (float)rng.NextDouble() * total;
        foreach (var kv in weights)
        {
            roll -= kv.Value;
            if (roll <= 0f) return kv.Key;
        }
        return Element.Physical;
    }

    /// <summary>Reduces effective RPS penalty when augment tier is high.</summary>
    public static float GetMatchupMitigation(AugmentQualityTier tier)
    {
        return tier switch
        {
            AugmentQualityTier.Elite => 0.75f,
            AugmentQualityTier.High => 0.50f,
            AugmentQualityTier.Medium => 0.25f,
            _ => 0f
        };
    }
}
