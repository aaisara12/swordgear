#nullable enable

using UnityEngine;

/// <summary>Tagged area where arena props (pillars, crates) may spawn.</summary>
public class PropSpawnZone : MonoBehaviour
{
    [SerializeField] private string zoneId = "default";
    [SerializeField] private int maxProps = 3;

    public string ZoneId => zoneId;
    public int MaxProps => maxProps;
}
