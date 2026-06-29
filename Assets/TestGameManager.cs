using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Test harness for linear encounter generation (replaces legacy RoundGenerator flow).
/// </summary>
public class TestGameManager : MonoBehaviour
{
    [Header("UI References")]
    public Text? previewText;
    public Button? startRoundButton;

    [Header("Generation")]
    [SerializeField] private WaveComposerSettings waveSettings = new WaveComposerSettings();
    [SerializeField] private EnemyCatalog? enemyCatalog;
    [SerializeField] private ArenaLayoutTemplate? fallbackLayout;

    [Header("Output")]
    [SerializeField] private TriggerEventChannelSO? openShopEventChannel;

    private readonly List<LevelBlueprint> _blueprints = new List<LevelBlueprint>();
    private int _levelIndex;

    private void Start()
    {
        GenerateAndShowPreviews();

        if (startRoundButton != null)
        {
            startRoundButton.onClick.AddListener(OnStartRoundClicked);
            startRoundButton.interactable = true;
            var label = startRoundButton.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = "START ROUND";
        }

        if (LevelLoader.Instance != null)
        {
            LevelLoader.Instance.OnLevelClear += HandleLevelClear;
        }
    }

    private void GenerateAndShowPreviews()
    {
        _blueprints.Clear();
        _levelIndex = 0;

        if (enemyCatalog == null)
        {
            Debug.LogError("TestGameManager: assign EnemyCatalog in inspector.");
            return;
        }

        int global = 0;
        int step = 0;
        var block = LinearRunGenerator.GenerateBlock(0, ref global, ref step, 42);
        string preview = "--- LINEAR BLOCK ---\n\n";

        foreach (RunStep runStep in block)
        {
            if (runStep.Type != RunStepType.Combat || runStep.Combat == null) continue;
            LevelBlueprint bp = EncounterBuilder.Build(
                runStep.Combat,
                waveSettings,
                enemyCatalog,
                fallbackLayout);
            _blueprints.Add(bp);

            preview += $"Combat {runStep.Combat.GlobalCombatIndex + 1}: {runStep.Combat.Theme}\n";
            preview += $"  Element: {runStep.Combat.Preview.PrimaryElement}\n";
            preview += $"  Waves: {bp.Waves.Count}\n\n";
        }

        if (previewText != null) previewText.text = preview;
    }

    public void OnStartRoundClicked()
    {
        if (startRoundButton != null) startRoundButton.interactable = false;
        LoadNextLevel();
    }

    private void LoadNextLevel()
    {
        if (_levelIndex >= _blueprints.Count || LevelLoader.Instance == null) return;
        LevelLoader.Instance.LoadLevel(_blueprints[_levelIndex]);
    }

    private void HandleLevelClear()
    {
        _levelIndex++;
        if (_levelIndex < _blueprints.Count)
        {
            if (startRoundButton != null)
            {
                startRoundButton.interactable = true;
                var label = startRoundButton.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = $"PROCEED TO LEVEL {_levelIndex + 1}";
            }
            return;
        }

        openShopEventChannel?.RaiseEventTriggered();
        _levelIndex = 0;
        GenerateAndShowPreviews();
        if (startRoundButton != null)
        {
            startRoundButton.interactable = true;
            var label = startRoundButton.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = "START NEW ROUND";
        }
    }
}
