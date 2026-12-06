using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// The firefly's glow is both its health and the fuel for the light pulse.
// It drains slowly over time, drops when shadows hit you, and refills at glowing flowers.
// The player's Point Light 2D grows and shrinks with the glow, and every rescued
// firefly in this level makes the light a little bigger.
public class GlowMeter : MonoBehaviour
{
    [SerializeField] private float maxGlow = 100f;
    [Tooltip("Glow lost per second just from being out in the dark.")]
    [SerializeField] private float drainPerSecond = 1.5f;
    [Tooltip("Seconds of invulnerability after a hit, so one touch isn't counted every frame.")]
    [SerializeField] private float hitCooldown = 0.8f;

    [Header("Light")]
    [Tooltip("Light radius at zero glow, as a fraction of the base radius.")]
    [SerializeField] private float minRadiusFraction = 0.45f;
    [Tooltip("Extra radius added per rescued firefly in this level.")]
    [SerializeField] private float radiusPerFirefly = 0.35f;

    private Light2D glowLight;
    private float baseRadius = 2f;
    private float baseIntensity = 3f;
    private float hitTimer;
    private bool emptied;

    public float Glow { get; private set; }
    public float MaxGlow { get => maxGlow; set { maxGlow = value; Glow = Mathf.Min(Glow, maxGlow); } }
    public float DrainPerSecond { get => drainPerSecond; set => drainPerSecond = value; }
    /// <summary>Difficulty scaling for damage (set by LevelManager).</summary>
    public float DamageMultiplier { get; set; } = 1f;
    public float Fraction => maxGlow > 0f ? Glow / maxGlow : 0f;

    /// <summary>Raised whenever glow changes (HUD listens to this).</summary>
    public event Action<float, float> GlowChanged;
    /// <summary>Raised once when glow hits zero.</summary>
    public event Action GlowEmptied;
    /// <summary>Raised when a hit actually lands (for flashes and sounds).</summary>
    public event Action Damaged;

    private void Awake()
    {
        glowLight = GetComponentInChildren<Light2D>();
        if (glowLight != null)
        {
            baseRadius = glowLight.pointLightOuterRadius;
            baseIntensity = glowLight.intensity;
        }
        Glow = maxGlow;
    }

    private void OnEnable()
    {
        FireflyCollectible.Collected += OnFireflyCollected;
    }

    private void OnDisable()
    {
        FireflyCollectible.Collected -= OnFireflyCollected;
    }

    private void Start()
    {
        Notify();
    }

    private void Update()
    {
        hitTimer -= Time.deltaTime;
        if (!emptied && drainPerSecond > 0f)
        {
            Change(-drainPerSecond * Time.deltaTime);
        }
        UpdateLight();
    }

    /// <summary>Spend glow (for the light pulse). Returns false if there isn't enough.</summary>
    public bool TrySpend(float amount)
    {
        if (Glow < amount || emptied)
        {
            return false;
        }
        Change(-amount);
        return true;
    }

    /// <summary>Damage from shadows or pits. Ignored during the short hit cooldown.</summary>
    public void TakeDamage(float amount)
    {
        if (hitTimer > 0f || emptied)
        {
            return;
        }
        hitTimer = hitCooldown;
        Change(-amount * DamageMultiplier);
        Damaged?.Invoke();
    }

    public void Refill(float amount)
    {
        if (emptied)
        {
            return;
        }
        Change(amount);
    }

    /// <summary>Fully restore glow (used after retrying from a checkpoint).</summary>
    public void ResetGlow()
    {
        emptied = false;
        Glow = maxGlow;
        Notify();
    }

    private void Change(float delta)
    {
        Glow = Mathf.Clamp(Glow + delta, 0f, maxGlow);
        Notify();
        if (Glow <= 0f && !emptied)
        {
            emptied = true;
            GlowEmptied?.Invoke();
        }
    }

    private void Notify()
    {
        GlowChanged?.Invoke(Glow, maxGlow);
    }

    private void UpdateLight()
    {
        if (glowLight == null)
        {
            return;
        }

        int rescued = LevelManager.Instance != null ? LevelManager.Instance.FirefliesThisRun : 0;
        float fullRadius = baseRadius + rescued * radiusPerFirefly;
        float targetRadius = Mathf.Lerp(fullRadius * minRadiusFraction, fullRadius, Fraction);

        // Flicker gently when glow is low so the player notices.
        float flicker = Fraction < 0.25f ? 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 8f, 0f) : 1f;

        glowLight.pointLightOuterRadius = Mathf.Lerp(glowLight.pointLightOuterRadius, targetRadius, 6f * Time.deltaTime);
        glowLight.intensity = baseIntensity * Mathf.Lerp(0.6f, 1f, Fraction) * flicker;
    }

    private void OnFireflyCollected(FireflyCollectible firefly)
    {
        // A rescued firefly also gives back some glow.
        Refill(maxGlow * 0.25f);
    }
}
