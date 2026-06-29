#nullable enable

using System;
using UnityEngine;

[Serializable]
public class WaveComposerSettings
{
    [Header("Waves per combat")]
    [Min(1)] public int minWaves = 2;
    [Min(1)] public int maxWaves = 3;

    [Header("Enemies")]
    [Min(1)] public int baseEnemiesPerWave = 3;
    [Min(0)] public int enemiesPerCycleBonus = 1;
    [Range(0f, 1f)] public float physicalFodderRatio = 0.25f;
    [Range(0f, 0.5f)] public float spawnStaggerSeconds = 0.4f;
    [Range(0f, 1f)] public float eliteChancePerCycle = 0.08f;

    [Header("Scaling")]
    public float hpPerCycleMultiplier = 0.12f;
    public float waveDelaySeconds = 1.5f;

    [Header("Theme weights (cycle 1+)")]
    [Range(0f, 1f)] public float singleFocusWeight = 0.15f;
    [Range(0f, 1f)] public float dualMixWeight = 0.40f;
    [Range(0f, 1f)] public float fullMixWeight = 0.35f;
    [Range(0f, 1f)] public float counterBuildWeight = 0.10f;
}
