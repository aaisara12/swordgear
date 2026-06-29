#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ObstacleCatalog", menuName = "Scriptable Objects/ObstacleCatalog")]
public class ObstacleCatalog : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public string Id;
        public GameObject Prefab;
        public bool Destructible;
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();

    public IReadOnlyList<Entry> Entries => entries;

    public GameObject? GetPrefab(string id)
    {
        foreach (Entry entry in entries)
        {
            if (entry.Id == id && entry.Prefab != null)
            {
                return entry.Prefab;
            }
        }
        return null;
    }
}
