#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemyCatalog", menuName = "Scriptable Objects/EnemyCatalog")]
public class EnemyCatalog : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public Element Element;
        public EnemyArchetype Archetype;
        public GameObject Prefab;
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();

    public GameObject? GetPrefab(Element element, EnemyArchetype archetype)
    {
        foreach (Entry entry in entries)
        {
            if (entry.Element == element && entry.Archetype == archetype && entry.Prefab != null)
            {
                return entry.Prefab;
            }
        }
        return null;
    }

    public IReadOnlyList<Entry> Entries => entries;
}
