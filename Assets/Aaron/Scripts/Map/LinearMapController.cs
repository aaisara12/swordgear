#nullable enable

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Linear run map interstitial: scrolling rail, token animates forward after each step, no player routing.
/// </summary>
public class LinearMapController : MonoBehaviour
{
    [Header("Rail")]
    [SerializeField] private RectTransform? railContainer;
    [SerializeField] private RectTransform? playerToken;
    [SerializeField] private Image? combatNodePrefab;
    [SerializeField] private Image? upgradeNodePrefab;
    [SerializeField] private float nodeSpacing = 120f;
    [SerializeField] private int visibleNodeCount = 12;
    [SerializeField] private float tokenYOffset = -42f;

    [Header("Animation")]
    [SerializeField] private float tokenMoveDuration = 0.85f;
    [SerializeField] private float postAnimationDelay = 0.35f;
    [SerializeField] private CanvasGroup? fadeGroup;

    [Header("Other Scenes")]
    [SerializeField] private BoolEventChannelSO? combatHudVisibilityChannel;

    private readonly List<Image> _spawnedNodes = new List<Image>();
    private Coroutine? _sequenceCoroutine;
    private float _scrollOffset;

    private void OnEnable()
    {
        if (RunManager.Instance != null)
        {
            RunManager.Instance.OnRunChanged += RebuildRail;
            RunManager.Instance.EnsureRunStarted();
        }

        combatHudVisibilityChannel?.RaiseDataChanged(false);
        PlayerGameplayManager.Instance?.DespawnPawn();
        Time.timeScale = 1f;

        RebuildRail();
        StartInterstitialSequence();
    }

    private void OnDisable()
    {
        if (RunManager.Instance != null)
        {
            RunManager.Instance.OnRunChanged -= RebuildRail;
        }

        if (_sequenceCoroutine != null)
        {
            StopCoroutine(_sequenceCoroutine);
            _sequenceCoroutine = null;
        }
    }

    private void RebuildRail()
    {
        ClearNodes();
        if (railContainer == null || RunManager.Instance?.Run == null) return;

        LinearRunState run = RunManager.Instance.Run;
        int anchor = Mathf.Max(0, run.CurrentStepIndex - 1);
        int end = Mathf.Min(run.Steps.Count, anchor + visibleNodeCount);

        _scrollOffset = anchor * nodeSpacing;
        railContainer.anchoredPosition = new Vector2(-_scrollOffset, railContainer.anchoredPosition.y);

        for (int i = anchor; i < end; i++)
        {
            RunStep step = run.Steps[i];
            Image? prefab = step.Type == RunStepType.Upgrade ? upgradeNodePrefab : combatNodePrefab;
            if (prefab == null) continue;

            Image node = Instantiate(prefab, railContainer);
            var rt = node.rectTransform;
            rt.anchoredPosition = new Vector2(step.StepIndex * nodeSpacing, 0f);
            if (step.Completed)
            {
                node.color = new Color(0.35f, 0.75f, 0.4f, 1f);
            }
            else if (i == run.CurrentStepIndex)
            {
                node.color = Color.white;
            }
            else
            {
                node.color = new Color(0.85f, 0.85f, 0.9f, 1f);
            }
            _spawnedNodes.Add(node);
        }

        if (playerToken != null)
        {
            playerToken.SetAsLastSibling();
        }

        PositionTokenAtCurrent(run);
    }

    private void PositionTokenAtCurrent(LinearRunState run)
    {
        if (playerToken == null) return;
        float x = run.CurrentStepIndex * nodeSpacing;
        playerToken.anchoredPosition = new Vector2(x, tokenYOffset);
    }

    private void StartInterstitialSequence()
    {
        if (_sequenceCoroutine != null)
        {
            StopCoroutine(_sequenceCoroutine);
        }
        _sequenceCoroutine = StartCoroutine(InterstitialSequence());
    }

    private IEnumerator InterstitialSequence()
    {
        if (fadeGroup != null)
        {
            fadeGroup.alpha = 1f;
        }

        float waitStart = Time.unscaledTime;
        while (RunManager.Instance == null && Time.unscaledTime - waitStart < 5f)
        {
            yield return null;
        }

        RunManager? rm = RunManager.Instance;
        if (rm == null)
        {
            Debug.LogError("LinearMapController: RunManager.Instance is null; cannot advance run.");
            yield break;
        }

        rm.EnsureRunStarted();

        while (SceneTransitioner.Instance != null && SceneTransitioner.Instance.IsTransitioning)
        {
            yield return null;
        }

        LinearRunState? run = rm.Run;
        if (run == null)
        {
            Debug.LogError("LinearMapController: run state is null after EnsureRunStarted.");
            yield break;
        }

        bool pending = rm.ConsumePendingMapTransition();

        if (pending && playerToken != null && railContainer != null)
        {
            float fromX = playerToken.anchoredPosition.x;
            float toX = fromX + nodeSpacing;
            float fromScroll = _scrollOffset;
            float toScroll = fromScroll + nodeSpacing;
            float tokenY = tokenYOffset;
            float elapsed = 0f;
            while (elapsed < tokenMoveDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / tokenMoveDuration);
                _scrollOffset = Mathf.Lerp(fromScroll, toScroll, t);
                railContainer.anchoredPosition = new Vector2(-_scrollOffset, railContainer.anchoredPosition.y);
                playerToken.anchoredPosition = new Vector2(
                    Mathf.Lerp(fromX, toX, t),
                    tokenY);
                yield return null;
            }
            _scrollOffset = toScroll;
            RebuildRail();
        }

        yield return new WaitForSecondsRealtime(postAnimationDelay);

        rm.OnMapInterstitialComplete();
        _sequenceCoroutine = null;
    }

    private void ClearNodes()
    {
        foreach (Image img in _spawnedNodes)
        {
            if (img != null) Destroy(img.gameObject);
        }
        _spawnedNodes.Clear();
    }
}
