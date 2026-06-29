#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persistent owner of the linear run (Combat×3 → Upgrade → repeat).
/// Lives on CoreSystems.prefab across scene swaps.
/// </summary>
public class RunManager : MonoBehaviour
{
    public static RunManager? Instance { get; private set; }

    [Header("Generation")]
    [SerializeField] private WaveComposerSettings waveSettings = new WaveComposerSettings();
    [SerializeField] private EnemyCatalog? enemyCatalog;
    [SerializeField] private ArenaLayoutTemplate? fallbackCombatLayout;
    [SerializeField] private ArenaLayoutTemplate? shopLayout;
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int fixedSeed = 12345;

    [Header("Scene Transitions")]
    [SerializeField] private StringEventChannelSO? sceneChangeRequestChannel;
    [SerializeField] private SceneReference mapScene = new SceneReference();
    [SerializeField] private SceneReference arenaScene = new SceneReference();
    [SerializeField] private SceneReference runEndScene = new SceneReference();

    [Header("Run Lifecycle")]
    [SerializeField] private TriggerEventChannelSO? playerDefeatedChannel;
    [SerializeField] private UltimateChargeTracker? ultimateChargeTracker;

    private LinearRunState? _run;
    private int _globalCombatIndex;
    private int _nextStepIndex;
    private bool _pendingMapTransition;

    public LinearRunState? Run => _run;
    public bool HasActiveRun => _run != null;
    public CombatEncounter? CurrentCombat => _run?.CurrentCombat;
    public bool IsUpgradeStep => _run?.IsUpgradeStep ?? false;
    public IReadOnlyList<CombatEncounter> PreviewBlock =>
        _run?.PreviewBlock ?? (IReadOnlyList<CombatEncounter>)System.Array.Empty<CombatEncounter>();

    public event Action? OnRunChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (playerDefeatedChannel != null)
        {
            playerDefeatedChannel.OnEventTriggered += HandlePlayerDefeated;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (playerDefeatedChannel != null)
        {
            playerDefeatedChannel.OnEventTriggered -= HandlePlayerDefeated;
        }
    }

    public void StartNewRun()
    {
        GenerateFreshRun();
        _run!.CurrentStepIndex = 0;
        _pendingMapTransition = false;
        RequestScene(mapScene);
    }

    public void EnsureRunStarted()
    {
        if (_run != null) return;
        GenerateFreshRun();
        if (_run!.Steps.Count > 0)
        {
            _run.CurrentStepIndex = 0;
        }
    }

    private void GenerateFreshRun()
    {
        int seed = useRandomSeed ? Environment.TickCount : fixedSeed;
        _run = new LinearRunState { RunSeed = seed };
        _globalCombatIndex = 0;
        _nextStepIndex = 0;

        var block = LinearRunGenerator.GenerateBlock(0, ref _globalCombatIndex, ref _nextStepIndex, seed);
        _run.AppendBlock(block);

        ResetRunLongState();
        OnRunChanged?.Invoke();
    }

    private void ResetRunLongState()
    {
        PlayerGameplayManager.Instance?.InitializeHealthForNewRun();
        ComboSystem.Instance?.ResetForNewRun();
        UltimateChargeTracker? tracker = ultimateChargeTracker != null
            ? ultimateChargeTracker
            : UltimateChargeTracker.Instance;
        tracker?.ResetForNewRun();
        Time.timeScale = 1f;
    }

    public void ClearRun()
    {
        _run = null;
        OnRunChanged?.Invoke();
    }

    private void HandlePlayerDefeated() => ClearRun();

    /// <summary>Called after map interstitial animation — load the current step's scene.</summary>
    public void BeginCurrentStep()
    {
        if (_run?.CurrentStep == null) return;

        if (_run.CurrentStep.Type == RunStepType.Combat)
        {
            RequestScene(arenaScene);
        }
        else
        {
            EnterUpgradeHub();
        }
    }

    /// <summary>Portal exited from combat — show map interstitial, then advance.</summary>
    public void HandleCombatPortalExited()
    {
        _pendingMapTransition = true;
        RequestScene(mapScene);
    }

    /// <summary>Player finished upgrade hub — show map interstitial, then advance.</summary>
    public void HandleUpgradeComplete()
    {
        _pendingMapTransition = true;
        RequestScene(mapScene);
    }

    /// <summary>Legacy shop exit — same as upgrade hub complete.</summary>
    public void ReturnToMapAfterNode() => HandleUpgradeComplete();

    /// <summary>Called when map interstitial animation finishes.</summary>
    public void OnMapInterstitialComplete()
    {
        if (_run == null) return;

        if (_pendingMapTransition)
        {
            _run.AdvanceStep();
            EnsureMoreStepsQueued();
            _pendingMapTransition = false;
        }

        OnRunChanged?.Invoke();
        BeginCurrentStep();
    }

    private void EnsureMoreStepsQueued()
    {
        if (_run == null) return;
        int remaining = _run.Steps.Count - (_run.CurrentStepIndex + 1);
        if (remaining > 0) return;

        if (_run.PreviewBlock.Count >= LinearRunState.CombatsPerBlock)
        {
            var block = LinearRunGenerator.BlockFromEncounters(_run.PreviewBlock, ref _nextStepIndex);
            _run.AppendBlock(block);
            _run.PreviewBlock.Clear();
            return;
        }

        var generated = LinearRunGenerator.GenerateBlock(
            _run.CycleCount,
            ref _globalCombatIndex,
            ref _nextStepIndex,
            _run.RunSeed,
            PlayerLoadoutSnapshot.Capture());
        _run.AppendBlock(generated);
    }

    private void EnterUpgradeHub()
    {
        RequestScene(arenaScene);
    }

    public void OnUpgradeArenaLoaded()
    {
        GeneratePreviewBlockIfNeeded();
    }

    private void GeneratePreviewBlockIfNeeded()
    {
        if (_run == null || _run.PreviewBlock.Count > 0) return;

        int previewCycle = _run.CycleCount + 1;
        int previewGlobal = _globalCombatIndex;
        var previews = LinearRunGenerator.GeneratePreviewBlock(
            previewCycle,
            ref previewGlobal,
            _run.RunSeed,
            PlayerLoadoutSnapshot.Capture());
        _run.PreviewBlock.Clear();
        _run.PreviewBlock.AddRange(previews);
        _globalCombatIndex = previewGlobal;
        OnRunChanged?.Invoke();
    }

    public LevelBlueprint BuildBlueprintForCurrentStep()
    {
        if (_run?.CurrentStep == null)
        {
            throw new InvalidOperationException("No current run step.");
        }

        if (_run.CurrentStep.Type == RunStepType.Upgrade)
        {
            if (shopLayout == null)
            {
                throw new InvalidOperationException("RunManager: shopLayout is null.");
            }
            return EncounterBuilder.BuildShopLevel(shopLayout);
        }

        if (_run.CurrentCombat == null || enemyCatalog == null)
        {
            throw new InvalidOperationException("RunManager: missing combat or catalog.");
        }

        return EncounterBuilder.Build(
            _run.CurrentCombat,
            waveSettings,
            enemyCatalog,
            fallbackCombatLayout);
    }

    public bool ConsumePendingMapTransition() => _pendingMapTransition;

    public void ClearPendingMapTransition() => _pendingMapTransition = false;

    public void CompleteRun()
    {
        Time.timeScale = 1f;
        RequestScene(runEndScene);
        ClearRun();
    }

    private void RequestScene(SceneReference scene)
    {
        if (sceneChangeRequestChannel == null)
        {
            Debug.LogError("RunManager: sceneChangeRequestChannel is null.");
            return;
        }
        if (string.IsNullOrEmpty(scene.sceneName))
        {
            Debug.LogError("RunManager: target scene name is empty.");
            return;
        }
        sceneChangeRequestChannel.RaiseDataChanged(scene.sceneName);
    }
}
