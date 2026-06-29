#if UNITY_EDITOR
#nullable enable

using UnityEditor;
using UnityEngine;

/// <summary>Creates default EnemyCatalog asset with project enemy prefabs if missing.</summary>
public static class EnemyCatalogCreator
{
    private const string AssetPath = "Assets/Scripts/LevelGeneration/EnemyCatalog.asset";

    [MenuItem("SwordGear/Create Enemy Catalog")]
    public static void CreateCatalog()
    {
        var existing = AssetDatabase.LoadAssetAtPath<EnemyCatalog>(AssetPath);
        if (existing != null)
        {
            Debug.Log($"EnemyCatalog already exists at {AssetPath}");
            Selection.activeObject = existing;
            return;
        }

        var catalog = ScriptableObject.CreateInstance<EnemyCatalog>();
        AssetDatabase.CreateAsset(catalog, AssetPath);

        var so = new SerializedObject(catalog);
        var entries = so.FindProperty("entries");
        entries.ClearArray();

        AddEntry(entries, Element.Physical, EnemyArchetype.Melee, "MeleeEnemyPhysical");
        AddEntry(entries, Element.Physical, EnemyArchetype.Ranged, "RangedEnemyPhysical");
        AddEntry(entries, Element.Fire, EnemyArchetype.Melee, "MeleeEnemyFire");
        AddEntry(entries, Element.Fire, EnemyArchetype.Ranged, "RangedEnemyFire");
        AddEntry(entries, Element.Ice, EnemyArchetype.Melee, "MeleeEnemyIce");
        AddEntry(entries, Element.Ice, EnemyArchetype.Ranged, "RangedEnemyIce");
        AddEntry(entries, Element.Lightning, EnemyArchetype.Melee, "MeleeEnemyLightning");
        AddEntry(entries, Element.Lightning, EnemyArchetype.Ranged, "RangedEnemyLightning");

        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Selection.activeObject = catalog;
        Debug.Log($"Created EnemyCatalog at {AssetPath}");
    }

    private static void AddEntry(
        SerializedProperty entries,
        Element element,
        EnemyArchetype archetype,
        string prefabName)
    {
        GameObject? prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            $"Assets/Visuals/Prefabs/Enemies/{prefabName}.prefab");
        if (prefab == null)
        {
            Debug.LogWarning($"EnemyCatalogCreator: missing prefab {prefabName}");
            return;
        }

        int idx = entries.arraySize;
        entries.InsertArrayElementAtIndex(idx);
        var elem = entries.GetArrayElementAtIndex(idx);
        elem.FindPropertyRelative("Element").enumValueIndex = (int)element;
        elem.FindPropertyRelative("Archetype").enumValueIndex = (int)archetype;
        elem.FindPropertyRelative("Prefab").objectReferenceValue = prefab;
    }
}
#endif
