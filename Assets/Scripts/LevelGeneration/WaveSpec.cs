#nullable enable

using System;
using System.Collections.Generic;

[Serializable]
public class WaveSpec
{
    public float DelayBeforeSpawn = 1f;
    public List<EnemySpawnSpec> Spawns = new List<EnemySpawnSpec>();
    public float HpMultiplier = 1f;
}
