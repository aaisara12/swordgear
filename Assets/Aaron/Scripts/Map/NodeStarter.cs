#nullable enable

using UnityEngine;

/// <summary>
/// Drives arena load from <see cref="RunManager"/> linear run state.
/// Combat: composed waves + two-phase clear (waves → portal → map).
/// Upgrade: shop arena with roam zones (no waves).
/// </summary>
public class NodeStarter : MonoBehaviour
{
    [Header("Combat HUD")]
    [SerializeField] private BoolEventChannelSO? combatHudVisibilityChannel;

    [Header("Stage Complete")]
    [SerializeField] private BoolEventChannelSO? stageCompleteVisibilityChannel;
    [SerializeField] private ComboPerformanceEventChannelSO? stageCompletePerformanceChannel;

    private LevelLoader? _levelLoader;

    private void Start()
    {
        if (RunManager.Instance == null)
        {
            Debug.LogError("NodeStarter: RunManager.Instance is null.");
            return;
        }

        RunManager.Instance.EnsureRunStarted();

        _levelLoader = LevelLoader.Instance;
        if (_levelLoader == null)
        {
            Debug.LogError("NodeStarter: LevelLoader.Instance is null.");
            return;
        }

        combatHudVisibilityChannel?.RaiseDataChanged(true);

        if (RunManager.Instance.IsUpgradeStep)
        {
            StartUpgrade();
            return;
        }

        StartCombat();
    }

    private void StartCombat()
    {
        if (_levelLoader == null) return;

        LevelBlueprint blueprint = RunManager.Instance!.BuildBlueprintForCurrentStep();

        _levelLoader.OnWavesComplete += HandleWavesComplete;
        _levelLoader.OnLevelClear += HandleCombatPortalExited;
        _levelLoader.LoadLevel(blueprint);
    }

    private void StartUpgrade()
    {
        LevelBlueprint blueprint = RunManager.Instance!.BuildBlueprintForCurrentStep();
        RunManager.Instance.OnUpgradeArenaLoaded();
        _levelLoader!.LoadLevel(blueprint);
    }

    private void HandleWavesComplete()
    {
        if (stageCompletePerformanceChannel != null && ComboSystem.Instance != null)
        {
            stageCompletePerformanceChannel.RaiseDataChanged(
                ComboSystem.Instance.GetCurrentLevelPerformance());
        }
        stageCompleteVisibilityChannel?.RaiseDataChanged(true);
    }

    private void HandleCombatPortalExited()
    {
        Unsubscribe();
        stageCompleteVisibilityChannel?.RaiseDataChanged(false);
        RunManager.Instance?.HandleCombatPortalExited();
    }

    private void Unsubscribe()
    {
        if (_levelLoader == null) return;
        _levelLoader.OnWavesComplete -= HandleWavesComplete;
        _levelLoader.OnLevelClear -= HandleCombatPortalExited;
    }

    private void OnDestroy() => Unsubscribe();
}
