#nullable enable
// Runtime post-processing feedback (requires Main.asmdef → URP Core + Universal + Universal.2D references).

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Full-screen combat feedback via runtime post-processing Volumes layered above the base arena grade.
/// Self-contained singleton, created on first use.
///
/// Two separate channels so signals don't get confused (red = "I took damage" must NOT fire on kills):
///   • a RED VIGNETTE volume — spikes when the player is hit, and pulses gently at low health;
///   • a CHROMATIC-ABERRATION volume — a crunch on hits (extra) and a small blip on kills.
///
/// Each drives its Volume WEIGHT (not the effect intensity), so at rest (weight 0) it contributes nothing
/// and the base ArenaPostFX grade shows through unchanged. Only post-processing cameras (the arena) render
/// these, so the singleton is inert elsewhere.
/// </summary>
public class CombatFeedbackFX : MonoBehaviour
{
    private static CombatFeedbackFX? _instance;

    private Volume? _vignetteVolume;   // red vignette: player damage + low health
    private Volume? _chromaticVolume;  // chromatic aberration: hits (crunch) + kills

    private float _damagePulse;         // 0..1, decays after a hit
    private float _killPulse;           // 0..1, decays after a kill
    private float _healthFrac = 1f;

    private const float VignetteIntensity = 0.5f;
    private const float ChromaticIntensity = 0.6f;
    private const float DamageDecayPerSec = 3.2f;
    private const float KillDecayPerSec = 5f;
    private const float LowHealthThreshold = 0.35f;
    private const float LowHealthWeightMax = 0.3f;
    private const float HitChromaticScale = 0.8f;  // hits get slightly less CA than the vignette

    /// <summary>Red vignette + chromatic-aberration spike (player took damage). Strength 0..1.</summary>
    public static void DamagePulse(float strength = 1f)
    {
        EnsureInstance();
        _instance!._damagePulse = Mathf.Max(_instance._damagePulse, Mathf.Clamp01(strength));
    }

    /// <summary>A small chromatic-aberration crunch on a kill (no red — that would read as taking damage).</summary>
    public static void KillFlash()
    {
        EnsureInstance();
        _instance!._killPulse = Mathf.Max(_instance._killPulse, 0.35f);
    }

    private static void EnsureInstance()
    {
        if (_instance != null)
        {
            return;
        }

        var go = new GameObject("CombatFeedbackFX");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<CombatFeedbackFX>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        Build();
    }

    private void Build()
    {
        var vignetteProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        Vignette vig = vignetteProfile.Add<Vignette>();
        vig.color.Override(new Color(0.75f, 0.05f, 0.05f));
        vig.intensity.Override(VignetteIntensity);
        vig.smoothness.Override(1f);
        _vignetteVolume = MakeVolume(vignetteProfile);

        var chromaticProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        ChromaticAberration ca = chromaticProfile.Add<ChromaticAberration>();
        ca.intensity.Override(ChromaticIntensity);
        _chromaticVolume = MakeVolume(chromaticProfile);
    }

    private Volume MakeVolume(VolumeProfile profile)
    {
        Volume v = gameObject.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 20f; // above ArenaPostFX (priority 10)
        v.sharedProfile = profile;
        v.weight = 0f;    // at rest: no contribution
        return v;
    }

    private void Update()
    {
        if (_vignetteVolume == null || _chromaticVolume == null)
        {
            return;
        }

        // Unscaled so pulses still animate/decay during hit-stop (timeScale is near-zero then).
        float dt = Time.unscaledDeltaTime;
        _damagePulse = Mathf.Max(0f, _damagePulse - dt * DamageDecayPerSec);
        _killPulse = Mathf.Max(0f, _killPulse - dt * KillDecayPerSec);

        // Poll player health for the low-HP baseline vignette.
        PlayerGameplayManager? pm = PlayerGameplayManager.Instance;
        if (pm != null && pm.MaxHp > 0f)
        {
            _healthFrac = Mathf.Clamp01(pm.CurrentHp / pm.MaxHp);
        }

        float lowHpWeight = 0f;
        if (_healthFrac < LowHealthThreshold)
        {
            float t = Mathf.InverseLerp(LowHealthThreshold, 0.08f, _healthFrac);
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4.5f);
            lowHpWeight = Mathf.Lerp(0.08f, LowHealthWeightMax, t) * pulse;
        }

        _vignetteVolume.weight = Mathf.Clamp01(Mathf.Max(lowHpWeight, _damagePulse));
        _chromaticVolume.weight = Mathf.Clamp01(Mathf.Max(_damagePulse * HitChromaticScale, _killPulse));
    }
}
