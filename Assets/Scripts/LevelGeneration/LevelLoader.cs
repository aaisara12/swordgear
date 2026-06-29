#nullable enable

using UnityEngine;
using System.Collections.Generic;
using System;
using System.Collections;
using System.Linq;

public class LevelLoader : MonoBehaviour
{
    public static LevelLoader? Instance;

    [SerializeField] private GameObject? exitPortalPrefab;

    private LevelBlueprint? currentBlueprint;
    private int currentWaveIndex;
    private readonly List<EnemyController> activeEnemies = new List<EnemyController>();
    private readonly HashSet<EnemySpawnPoint> usedSpawnPoints = new HashSet<EnemySpawnPoint>();

    public event Action? OnLevelClear;
    public event Action? OnWavesComplete;
    public static event Action<int>? OnWaveIncoming;
    public static event Action? OnWaveCleared;

    private bool isWaveAdvancing;
    private GameObject? currentRoom;
    private LevelExitPortal? activePortal;
    private Coroutine? spawnCoroutine;

    private void Awake() { Instance = this; }

    public void RefreshMinimapIfLoaded()
    {
        if (currentRoom != null)
        {
            MinimapController.Instance?.Refresh(currentRoom);
        }
    }

    public void LoadLevel(LevelBlueprint blueprint)
    {
        ComboSystem.Instance?.ResetForNewLevel();

        Debug.Log(
            $"[LevelGen][LevelLoader] LoadLevel generatedRoom={(blueprint.GeneratedRoom != null ? blueprint.GeneratedRoom.name : "null")} " +
            $"layout={(blueprint.Layout != null ? blueprint.Layout.name : "null")} " +
            $"isUpgrade={blueprint.IsUpgradeLevel} isShop={blueprint.IsShopLevel} waves={blueprint.Waves.Count} " +
            $"primary={blueprint.PrimaryElement}");

        currentBlueprint = blueprint;
        currentWaveIndex = 0;
        isWaveAdvancing = false;

        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }

        if (currentRoom != null)
        {
            Destroy(currentRoom);
        }

        if (activePortal != null)
        {
            Destroy(activePortal.gameObject);
            activePortal = null;
        }

        if (blueprint.GeneratedRoom != null)
        {
            currentRoom = blueprint.GeneratedRoom;
        }
        else if (blueprint.Layout?.LevelPrefab != null)
        {
            currentRoom = Instantiate(blueprint.Layout.LevelPrefab);
        }
        else if (blueprint.Layout != null)
        {
            Debug.LogError("LevelLoader: layout has no LevelPrefab assigned.");
        }

        if (currentRoom != null)
        {
            MinimapController.Instance?.Refresh(currentRoom);
            SpawnPlayerAtMarker();
            Debug.Log(
                $"[LevelGen][LevelLoader] Current room '{currentRoom.name}' children={currentRoom.transform.childCount} " +
                $"spawnMarkers={currentRoom.GetComponentsInChildren<EnemySpawnPoint>().Length}");
        }

        if (blueprint.IsShopLevel || blueprint.IsUpgradeLevel)
        {
            return;
        }

        StartNextWave();
    }

    private void SpawnPlayerAtMarker()
    {
        if (currentRoom == null) return;
        var marker = currentRoom.GetComponentInChildren<PlayerSpawnMarker>();
        if (marker != null)
        {
            Debug.Log($"[LevelGen][LevelLoader] Spawning player at marker '{marker.name}' pos={marker.transform.position}");
            PlayerGameplayManager.Instance?.SpawnPawnAtLocation(marker.transform);
        }
        else
        {
            Debug.LogWarning("[LevelGen][LevelLoader] No PlayerSpawnMarker found in current room.");
        }
    }

    private void StartNextWave()
    {
        if (currentBlueprint == null) return;

        if (currentWaveIndex >= currentBlueprint.Waves.Count)
        {
            HandleAllWavesCleared();
            return;
        }

        WaveSpec wave = currentBlueprint.Waves[currentWaveIndex];
        Debug.Log(
            $"[LevelGen][LevelLoader] Starting wave index={currentWaveIndex} delay={wave.DelayBeforeSpawn} " +
            $"spawns={wave.Spawns.Count} hpMult={wave.HpMultiplier}");
        OnWaveIncoming?.Invoke(currentWaveIndex + 1);
        Invoke(nameof(SpawnEnemiesForWave), wave.DelayBeforeSpawn);
    }

    private void HandleAllWavesCleared()
    {
        ComboSystem.Instance?.OnLevelFinished();
        OnWavesComplete?.Invoke();
        SpawnExitPortal();
        CleanupWaveSubscriptions();
    }

    private void SpawnExitPortal()
    {
        if (currentRoom == null) return;
        var exitPoint = currentRoom.GetComponentInChildren<ExitSpawnPoint>();
        if (exitPoint == null)
        {
            Debug.LogWarning("LevelLoader: no ExitSpawnPoint; clearing level immediately.");
            NotifyPlayerExitedPortal();
            return;
        }

        GameObject portalGo;
        if (exitPortalPrefab != null)
        {
            portalGo = Instantiate(exitPortalPrefab, exitPoint.transform.position, Quaternion.identity, currentRoom.transform);
            Debug.Log($"[LevelGen][LevelLoader] Spawned exit portal prefab '{exitPortalPrefab.name}' at {exitPoint.transform.position}");
        }
        else
        {
            portalGo = new GameObject("ExitPortal");
            portalGo.transform.SetParent(currentRoom.transform, false);
            portalGo.transform.position = exitPoint.transform.position;
            var col = portalGo.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.6f;
            portalGo.AddComponent<LevelExitPortal>();
            var sr = portalGo.AddComponent<SpriteRenderer>();
            sr.color = new Color(0.3f, 0.9f, 1f, 0.85f);
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            portalGo.transform.localScale = Vector3.one * 1.2f;
            Debug.Log($"[LevelGen][LevelLoader] Spawned fallback exit portal at {exitPoint.transform.position}");
        }

        activePortal = portalGo.GetComponent<LevelExitPortal>();
        if (activePortal == null)
        {
            activePortal = portalGo.AddComponent<LevelExitPortal>();
        }
        activePortal.Activate(this);
    }

    public void NotifyPlayerExitedPortal()
    {
        OnLevelClear?.Invoke();
    }

    private void SpawnEnemiesForWave()
    {
        if (currentBlueprint == null) return;
        isWaveAdvancing = false;
        usedSpawnPoints.Clear();

        WaveSpec wave = currentBlueprint.Waves[currentWaveIndex];
        EnemySpawnPoint[] spawnPoints = FindObjectsByType<EnemySpawnPoint>(FindObjectsSortMode.None);
        Debug.Log($"[LevelGen][LevelLoader] Found enemy spawn points count={spawnPoints.Length}");
        if (spawnPoints.Length == 0)
        {
            Debug.LogWarning("[LevelGen][LevelLoader] No EnemySpawnPoint objects found.");
            return;
        }

        spawnCoroutine = StartCoroutine(SpawnWaveCoroutine(wave, spawnPoints));
    }

    private IEnumerator SpawnWaveCoroutine(WaveSpec wave, EnemySpawnPoint[] spawnPoints)
    {
        float stagger = 0.4f;
        foreach (EnemySpawnSpec spec in wave.Spawns)
        {
            for (int i = 0; i < spec.Count; i++)
            {
                EnemySpawnPoint point = PickSpawnPoint(spawnPoints);
                GameObject? prefab = currentBlueprint?.EnemyCatalog?.GetPrefab(spec.Element, spec.Archetype);
                if (prefab == null)
                {
                    Debug.LogWarning($"LevelLoader: no prefab for {spec.Element} {spec.Archetype}");
                    continue;
                }

                Debug.Log(
                    $"[LevelGen][LevelLoader] Spawning enemy prefab='{prefab.name}' element={spec.Element} " +
                    $"archetype={spec.Archetype} elite={spec.IsElite} atPoint='{point.name}' lane='{point.Lane}' pos={point.transform.position}");

                GameObject enemyGo = Instantiate(prefab, point.transform.position, Quaternion.identity);
                EnemyController? enemyController = enemyGo.GetComponent<EnemyController>();
                if (enemyController != null)
                {
                    float hpScale = wave.HpMultiplier * (currentBlueprint?.HpScale ?? 1f);
                    if (spec.IsElite) hpScale *= 1.5f;
                    enemyController.ApplySpawnModifiers(hpScale, 1f);
                    enemyController.OnDeath += EnemyDied;
                    activeEnemies.Add(enemyController);
                }

                yield return new WaitForSeconds(stagger);
            }
        }

        spawnCoroutine = null;
    }

    private EnemySpawnPoint PickSpawnPoint(EnemySpawnPoint[] spawnPoints)
    {
        var available = spawnPoints.Where(p => !usedSpawnPoints.Contains(p)).ToArray();
        if (available.Length == 0)
        {
            usedSpawnPoints.Clear();
            available = spawnPoints;
        }

        int idx = UnityEngine.Random.Range(0, available.Length);
        usedSpawnPoints.Add(available[idx]);
        return available[idx];
    }

    public void EnemyDied()
    {
        StartCoroutine(CheckWaveCompletionNextFrame());
    }

    private IEnumerator CheckWaveCompletionNextFrame()
    {
        yield return new WaitForEndOfFrame();
        activeEnemies.RemoveAll(e => e == null);

        if (activeEnemies.Count == 0 && !isWaveAdvancing)
        {
            isWaveAdvancing = true;
            OnWaveCleared?.Invoke();
            currentWaveIndex++;
            StartNextWave();
        }
    }

    public void AdvanceManually()
    {
        HandleAllWavesCleared();
    }

    private void CleanupWaveSubscriptions()
    {
        foreach (EnemyController enemy in activeEnemies)
        {
            if (enemy != null)
            {
                enemy.OnDeath -= EnemyDied;
            }
        }
        activeEnemies.Clear();
    }
}
