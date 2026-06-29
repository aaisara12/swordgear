#nullable enable

using System.Collections.Generic;
using UnityEngine;

public class LevelBlueprint
{
    public ArenaLayoutTemplate? Layout;
    public GameObject? GeneratedRoom;
    public List<WaveSpec> Waves = new List<WaveSpec>();
    public EnemyCatalog? EnemyCatalog;
    public float HpScale = 1f;
    public bool IsShopLevel;
    public bool IsUpgradeLevel;
    public Element PrimaryElement;
}
