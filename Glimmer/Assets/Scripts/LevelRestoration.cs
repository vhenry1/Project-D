using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The grey-to-color shift. Each level starts washed out and dim; every lantern lit,
// sleeping plant woken, and firefly rescued restores part of it. Restoration drives a
// post-processing saturation change and brightens the level's Global Light 2D.
//
// LevelManager adds this automatically to every level.
public class LevelRestoration : MonoBehaviour
{
    [SerializeField] private float greySaturation = -70f;
    [SerializeField] private float restoredSaturation = 8f;
    [Tooltip("Global light intensity multiplier once fully restored.")]
    [SerializeField] private float restoredLightBoost = 1.8f;
    [SerializeField] private Color restoredLightTint = new Color(0.85f, 0.85f, 1f);
    [Tooltip("How quickly the colors catch up (fraction per second).")]
    [SerializeField] private float blendSpeed = 0.5f;

    private int total;
    private int restored;
    private float shown;
    private ColorAdjustments colorAdjustments;
    private VolumeProfile profile;
    private Light2D globalLight;
    private float baseIntensity;
    private Color baseColor;

    /// <summary>0 = grey, 1 = fully restored.</summary>
    public float Progress => total > 0 ? (float)restored / total : 0f;
    public event Action<float> ProgressChanged;

    private void Awake()
    {
        total = FindObjectsByType<Lantern>(FindObjectsSortMode.None).Length
              + FindObjectsByType<SleepingPlant>(FindObjectsSortMode.None).Length
              + FindObjectsByType<FireflyCollectible>(FindObjectsSortMode.None).Length;

        foreach (Light2D light in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
        {
            if (light.lightType == Light2D.LightType.Global)
            {
                globalLight = light;
                baseIntensity = light.intensity;
                baseColor = light.color;
                break;
            }
        }

        // A global post-processing volume made in code, so levels don't need one set up.
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        colorAdjustments = profile.Add<ColorAdjustments>(true);
        colorAdjustments.saturation.Override(greySaturation);
        Volume volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 50f;
        volume.sharedProfile = profile;

        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        Lantern.Lit += OnRestored;
        SleepingPlant.Woke += OnRestored;
        FireflyCollectible.Collected += OnRestored;
        Apply(0f);
    }

    private void OnDestroy()
    {
        Lantern.Lit -= OnRestored;
        SleepingPlant.Woke -= OnRestored;
        FireflyCollectible.Collected -= OnRestored;
        if (profile != null) Destroy(profile);
    }

    private void OnRestored(Component source)
    {
        restored = Mathf.Min(restored + 1, total);
        ProgressChanged?.Invoke(Progress);
    }

    private void Update()
    {
        shown = Mathf.MoveTowards(shown, Progress, blendSpeed * Time.deltaTime);
        Apply(shown);
    }

    private void Apply(float amount)
    {
        // Ease so the first few lanterns make a visible difference.
        float k = Mathf.Sqrt(Mathf.Clamp01(amount));
        colorAdjustments.saturation.value = Mathf.Lerp(greySaturation, restoredSaturation, k);
        if (globalLight != null)
        {
            globalLight.intensity = baseIntensity * Mathf.Lerp(1f, restoredLightBoost, k);
            globalLight.color = Color.Lerp(baseColor, restoredLightTint, k);
        }
    }
}
