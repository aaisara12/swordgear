#nullable enable

using UnityEngine;

/// <summary>
/// Title Play button — starts a fresh linear run and loads the map interstitial.
/// </summary>
public class TitlePlayButtonHandler : MonoBehaviour
{
    public void OnPlayClicked()
    {
        if (RunManager.Instance == null)
        {
            Debug.LogError("TitlePlayButtonHandler: RunManager.Instance is null. Is CoreSystems loaded?");
            return;
        }

        RunManager.Instance.StartNewRun();
    }
}
