#nullable enable

using TMPro;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the "Stage Complete" overlay with a performance summary.
/// Visibility and data are driven by event channels, and the panel auto-fades after a short delay.
/// </summary>
public class StageCompleteStateController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private BoolEventChannelSO? visibilityChannel;
    [SerializeField] private ComboPerformanceEventChannelSO? performanceChannel;

    [Header("Scene References")]
    [SerializeField] private GameObject? view;
    [SerializeField] private TMP_Text? pointsText;
    [SerializeField] private TMP_Text? maxComboText;
    [SerializeField] private Button? continueButton;

    [Header("Auto Hide")]
    [SerializeField] private bool autoHide = true;
    [SerializeField] private float visibleDuration = 3f;
    [SerializeField] private float fadeDuration = 0.75f;

    private CanvasGroup? _canvasGroup;
    private Coroutine? _hideCoroutine;

    private void Awake()
    {
        if (view == null)
        {
            Debug.LogError("StageCompleteStateController: view is null");
            return;
        }

        if (visibilityChannel == null)
        {
            Debug.LogError("StageCompleteStateController: visibilityChannel is null");
            return;
        }

        _canvasGroup = view.GetComponent<CanvasGroup>();
        if (_canvasGroup == null)
        {
            Debug.LogError("StageCompleteStateController: view is missing a CanvasGroup");
            return;
        }

        view.SetActive(false);

        visibilityChannel.OnDataChanged += HandleVisibilityChanged;

        if (performanceChannel != null)
        {
            performanceChannel.OnDataChanged += HandlePerformanceChanged;
        }

        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinuePressed);
        }
    }

    private void OnDestroy()
    {
        if (visibilityChannel != null)
        {
            visibilityChannel.OnDataChanged -= HandleVisibilityChanged;
        }

        if (performanceChannel != null)
        {
            performanceChannel.OnDataChanged -= HandlePerformanceChanged;
        }

        if (continueButton != null)
        {
            continueButton.onClick.RemoveListener(OnContinuePressed);
        }
    }

    private void HandleVisibilityChanged(bool isVisible)
    {
        if (view == null)
        {
            return;
        }

        if (_hideCoroutine != null)
        {
            StopCoroutine(_hideCoroutine);
            _hideCoroutine = null;
        }

        if (isVisible)
        {
            view.SetActive(true);
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
            }

            if (autoHide)
            {
                _hideCoroutine = StartCoroutine(AutoHideRoutine());
            }
        }
        else
        {
            HideImmediately();
        }
    }

    private void HandlePerformanceChanged(ComboPerformance performance)
    {
        if (pointsText != null)
        {
            pointsText.text = performance.TotalPointsThisLevel.ToString();
        }

        if (maxComboText != null)
        {
            maxComboText.text = $"{performance.MaxComboThisLevel}x";
        }
    }

    /// <summary>
    /// Optional close action if a button is present in the scene.
    /// </summary>
    public void OnContinuePressed()
    {
        HideImmediately();
    }

    private IEnumerator AutoHideRoutine()
    {
        yield return new WaitForSecondsRealtime(visibleDuration);

        if (view == null)
        {
            yield break;
        }

        if (_canvasGroup == null)
        {
            HideImmediately();
            yield break;
        }

        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            _canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            yield return null;
        }

        HideImmediately();
        _hideCoroutine = null;
    }

    private void HideImmediately()
    {
        if (view == null) return;

        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
        }

        view.SetActive(false);
    }
}
