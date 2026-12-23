using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The sun sets while you play. Progress goes from 0 (afternoon) to 1 (night).
/// We rotate the directional light (the sun), change its colour and intensity,
/// darken the fog, and lower the post-processing exposure so the whole picture
/// (including the baked lighting) gets darker. Fireflies appear when it gets dark.
/// </summary>
public class DayNightCycle : MonoBehaviour
{
    public Light sun;
    public Volume postProcessVolume;
    public ParticleSystem fireflies;

    [Header("Sun")]
    public float startElevation = 35f;   // degrees above the horizon
    public float endElevation = -8f;     // below the horizon = night
    public float sunAzimuth = 250f;
    public Gradient sunColor;
    public AnimationCurve sunIntensity = AnimationCurve.Linear(0f, 1.3f, 1f, 0.05f);

    [Header("Atmosphere")]
    public Gradient fogColor;
    public float dayExposure = 0f;
    public float nightExposure = -1.5f;
    public Color nightFilter = new Color(0.65f, 0.75f, 1f);

    [Range(0f, 1f)] public float progress;

    ColorAdjustments colorAdjustments;

    void Start()
    {
        if (postProcessVolume != null && postProcessVolume.profile != null)
            postProcessVolume.profile.TryGet(out colorAdjustments);
        Apply();
    }

    /// <summary>Called by the GameManager with the time that has passed (0..1).</summary>
    public void SetProgress(float value)
    {
        progress = Mathf.Clamp01(value);
        Apply();
    }

    void Apply()
    {
        if (sun != null)
        {
            float elevation = Mathf.Lerp(startElevation, endElevation, progress);
            sun.transform.rotation = Quaternion.Euler(elevation, sunAzimuth, 0f);
            sun.color = sunColor.Evaluate(progress);
            sun.intensity = sunIntensity.Evaluate(progress);
        }

        RenderSettings.fogColor = fogColor.Evaluate(progress);

        if (colorAdjustments != null)
        {
            colorAdjustments.postExposure.Override(Mathf.Lerp(dayExposure, nightExposure, progress * progress));
            colorAdjustments.colorFilter.Override(Color.Lerp(Color.white, nightFilter, progress));
        }

        if (fireflies != null)
        {
            var emission = fireflies.emission;
            emission.rateOverTime = Mathf.Lerp(0f, 25f, (progress - 0.4f) / 0.6f);
        }
    }
}
