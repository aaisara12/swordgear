#if UNITY_EDITOR
#nullable enable

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>One-click editor setup for level-gen overhaul scene/prefab wiring.</summary>
public static class SwordGearLevelGenSetup
{
    private const string ObstacleCatalogPath = "Assets/Scripts/LevelGeneration/ObstacleCatalog.asset";
    private const string PillarPrefabPath = "Assets/Visuals/Prefabs/Arena/ArenaPillar.prefab";
    private const string CratePrefabPath = "Assets/Visuals/Prefabs/Arena/ArenaCrate.prefab";
    private const string ExitPortalPrefabPath = "Assets/Visuals/Prefabs/Arena/ExitPortal.prefab";
    private const string ShopLevelPrefabPath = "Assets/Visuals/Prefabs/ShopLevel.prefab";
    private const string SquareArenaPath = "Assets/Scripts/LevelGeneration/ArenaLayouts/Square_Arena.asset";
    private const string CoreSystemsPath = "Assets/Aaron/Prefabs/CoreSystems.prefab";
    private const string MapScenePath = "Assets/Scenes/Main/Map.unity";
    private const string ArenaScenePath = "Assets/Scenes/Main/Arena.unity";
    private const string GoldShopUiPath = "Assets/Aaron/Prefabs/Shop/Gold Shop UI.prefab";
    private const string CombatNodePrefabPath = "Assets/Aaron/Prefabs/Map/LinearCombatNode.prefab";
    private const string UpgradeNodePrefabPath = "Assets/Aaron/Prefabs/Map/LinearUpgradeNode.prefab";
    private const string ShowAugmentChannelPath =
        "Assets/Aaron/ScriptableObjects/EventChannels/Augments Shop/ShowNextAugmentSetChannel.asset";

    [MenuItem("SwordGear/Setup/Run All Level Gen Scene Setup")]
    public static void RunAllSetup()
    {
        CleanupLegacyComponents();
        EnemyCatalogCreator.CreateCatalog();
        CreateObstacleCatalogAndProps();
        CreateExitPortalPrefab();
        CreateMapRailNodePrefabs();
        WireMapScene();
        WireUpgradeHubOnShopLevel();
        FixShopUiButtons();
        AssetDatabase.SaveAssets();
        Debug.Log("SwordGear: All level-gen scene setup steps finished.");
    }

    [MenuItem("SwordGear/Setup/Cleanup Legacy Level Gen")]
    public static void CleanupLegacyComponents()
    {
        RemoveRoundGeneratorFromCoreSystems();
        DeactivateLegacyMapUi();
        RemoveBasicGameLoopFromArena();
        DeleteIfExists("Assets/Aaron/Prefabs/Map/MapNodeButton.prefab");
        DeleteIfExists("Assets/Scripts/LevelGeneration/RoundGenerator.cs.meta");
        DeleteIfExists("Assets/Aaron/Scripts/RoundStarter.cs.meta");
        DeleteIfExists("Assets/StartNextRound.cs.meta");
        DeleteIfExists("Assets/Scripts/LevelGeneration/LevelTransitionType.cs.meta");
        AssetDatabase.SaveAssets();
        Debug.Log("SwordGear: Legacy level-gen components cleaned up.");
    }

    [MenuItem("SwordGear/Setup/Create Obstacle Catalog And Props")]
    public static void CreateObstacleCatalogAndProps()
    {
        EnsureFolder("Assets/Visuals/Prefabs/Arena");

        GameObject pillar = CreatePillarPrefab();
        GameObject crate = CreateCratePrefab();

        var catalog = AssetDatabase.LoadAssetAtPath<ObstacleCatalog>(ObstacleCatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<ObstacleCatalog>();
            AssetDatabase.CreateAsset(catalog, ObstacleCatalogPath);
        }

        var so = new SerializedObject(catalog);
        var entries = so.FindProperty("entries");
        entries.ClearArray();
        AddObstacleEntry(entries, "pillar", pillar, false);
        AddObstacleEntry(entries, "crate", crate, true);
        so.ApplyModifiedPropertiesWithoutUndo();

        var squareArena = AssetDatabase.LoadAssetAtPath<ArenaLayoutTemplate>(SquareArenaPath);
        if (squareArena != null)
        {
            squareArena.ObstacleCatalog = catalog;
            EditorUtility.SetDirty(squareArena);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("SwordGear: ObstacleCatalog + arena props created and linked to Square_Arena.");
    }

    [MenuItem("SwordGear/Setup/Create Exit Portal Prefab")]
    public static void CreateExitPortalPrefab()
    {
        EnsureFolder("Assets/Visuals/Prefabs/Arena");
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ExitPortalPrefabPath);
        if (existing != null)
        {
            WireExitPortalOnCoreSystems(existing);
            return;
        }

        var go = new GameObject("ExitPortal");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.color = new Color(0.3f, 0.9f, 1f, 0.9f);
        sr.sortingOrder = 10;
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        go.transform.localScale = Vector3.one * 1.2f;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.6f;
        go.AddComponent<LevelExitPortal>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, ExitPortalPrefabPath);
        Object.DestroyImmediate(go);
        WireExitPortalOnCoreSystems(prefab);
        Debug.Log("SwordGear: ExitPortal prefab created and wired on CoreSystems.");
    }

    [MenuItem("SwordGear/Setup/Create Map Rail Node Prefabs")]
    public static void CreateMapRailNodePrefabs()
    {
        EnsureFolder("Assets/Aaron/Prefabs/Map");
        CreateRailNodePrefab(CombatNodePrefabPath, new Color(0.9f, 0.35f, 0.3f, 1f), "LinearCombatNode");
        CreateRailNodePrefab(UpgradeNodePrefabPath, new Color(0.35f, 0.75f, 0.95f, 1f), "LinearUpgradeNode");
        Debug.Log("SwordGear: Map rail node prefabs created.");
    }

    [MenuItem("SwordGear/Setup/Wire Map Scene")]
    public static void WireMapScene()
    {
        CreateMapRailNodePrefabs();
        var scene = EditorSceneManager.OpenScene(MapScenePath, OpenSceneMode.Single);
        var controller = Object.FindFirstObjectByType<LinearMapController>();
        if (controller == null)
        {
            Debug.LogError("SwordGear: LinearMapController not found in Map scene.");
            return;
        }

        var so = new SerializedObject(controller);
        so.FindProperty("combatNodePrefab").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Image>(CombatNodePrefabPath);
        so.FindProperty("upgradeNodePrefab").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Image>(UpgradeNodePrefabPath);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("SwordGear: Map scene rail prefabs wired.");
    }

    [MenuItem("SwordGear/Setup/Wire Upgrade Hub On Shop Level")]
    public static void WireUpgradeHubOnShopLevel()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(ShopLevelPrefabPath);
        if (prefabRoot == null)
        {
            Debug.LogError($"SwordGear: could not load {ShopLevelPrefabPath}");
            return;
        }

        UpgradeHubBootstrap? bootstrap = prefabRoot.GetComponent<UpgradeHubBootstrap>();
        if (bootstrap == null)
        {
            bootstrap = prefabRoot.AddComponent<UpgradeHubBootstrap>();
        }

        var bootstrapSo = new SerializedObject(bootstrap);
        bootstrapSo.FindProperty("showAugmentChannel").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<TriggerEventChannelSO>(ShowAugmentChannelPath);
        bootstrapSo.FindProperty("goldShopUiPrefab").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>(GoldShopUiPath);
        bootstrapSo.FindProperty("previewFallbackLayout").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<ArenaLayoutTemplate>(SquareArenaPath);
        bootstrapSo.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, ShopLevelPrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);
        Debug.Log("SwordGear: UpgradeHubBootstrap wired on ShopLevel.prefab.");
    }

    [MenuItem("SwordGear/Setup/Fix Shop UI Continue Buttons")]
    public static void FixShopUiButtons()
    {
        RewireContinueButton(GoldShopUiPath);
        RewireContinueButton("Assets/Aaron/Prefabs/Shop/Augment Shop UI.prefab");
        Debug.Log("SwordGear: Shop UI continue buttons rewired to GearEditorUI.EndShopRound.");
    }

    private static void RewireContinueButton(string prefabPath)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null) return;

        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                string method = button.onClick.GetPersistentMethodName(i);
                string targetType = button.onClick.GetPersistentTarget(i)?.GetType().Name ?? string.Empty;
                if (method.Contains("StartNextRound") || targetType.Contains("StartNextRound"))
                {
                    button.onClick = new Button.ButtonClickedEvent();
                    var gearUi = root.GetComponentInChildren<GearEditorUI>(true);
                    if (gearUi != null)
                    {
                        UnityEditor.Events.UnityEventTools.AddPersistentListener(
                            button.onClick, gearUi.EndShopRound);
                    }
                }
            }
        }

        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static void RemoveRoundGeneratorFromCoreSystems()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(CoreSystemsPath);
        Transform? roundGen = root.transform.Find("Round Generator");
        if (roundGen != null)
        {
            Object.DestroyImmediate(roundGen.gameObject);
            PrefabUtility.SaveAsPrefabAsset(root, CoreSystemsPath);
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static void WireExitPortalOnCoreSystems(GameObject portalPrefab)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(CoreSystemsPath);
        var loader = root.GetComponentInChildren<LevelLoader>();
        if (loader != null)
        {
            var so = new SerializedObject(loader);
            so.FindProperty("exitPortalPrefab").objectReferenceValue = portalPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, CoreSystemsPath);
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static void DeactivateLegacyMapUi()
    {
        var scene = EditorSceneManager.OpenScene(MapScenePath, OpenSceneMode.Single);
        SetActiveIfFound("RestOverlay", false);
        SetActiveIfFound("EdgeContainer", false);
        EditorSceneManager.SaveScene(scene);
    }

    private static void RemoveBasicGameLoopFromArena()
    {
        var scene = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
        GameObject? loop = GameObject.Find("Basic Game Loop");
        if (loop != null)
        {
            Object.DestroyImmediate(loop);
            EditorSceneManager.SaveScene(scene);
        }
    }

    private static void SetActiveIfFound(string name, bool active)
    {
        GameObject? go = GameObject.Find(name);
        if (go != null) go.SetActive(active);
    }

    private static void CreateRailNodePrefab(string path, Color color, string name)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return;

        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(48f, 48f);
        var img = go.AddComponent<Image>();
        img.color = color;
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
        string folder = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }
        AssetDatabase.CreateFolder(parent, folder);
    }

    private static GameObject CreatePillarPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PillarPrefabPath);
        if (existing != null) return existing;

        var go = new GameObject("ArenaPillar");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.color = new Color(0.45f, 0.45f, 0.5f);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.9f, 0.9f);
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        go.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
        return PrefabUtility.SaveAsPrefabAsset(go, PillarPrefabPath);
    }

    private static GameObject CreateCratePrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(CratePrefabPath);
        if (existing != null) return existing;

        var go = new GameObject("ArenaCrate");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.color = new Color(0.55f, 0.35f, 0.2f);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.8f, 0.8f);
        go.AddComponent<DestructibleCrate>();
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return PrefabUtility.SaveAsPrefabAsset(go, CratePrefabPath);
    }

    private static void AddObstacleEntry(
        SerializedProperty entries,
        string id,
        GameObject prefab,
        bool destructible)
    {
        int idx = entries.arraySize;
        entries.InsertArrayElementAtIndex(idx);
        var elem = entries.GetArrayElementAtIndex(idx);
        elem.FindPropertyRelative("Id").stringValue = id;
        elem.FindPropertyRelative("Prefab").objectReferenceValue = prefab;
        elem.FindPropertyRelative("Destructible").boolValue = destructible;
    }

    private static void DeleteIfExists(string assetPath)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(assetPath) != null)
        {
            AssetDatabase.DeleteAsset(assetPath);
        }
    }
}
#endif
