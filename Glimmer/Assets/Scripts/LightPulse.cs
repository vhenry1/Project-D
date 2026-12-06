using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Anything that reacts to the firefly's light pulse (light platforms, sleeping plants,
/// shadow creatures) implements this.
/// </summary>
public interface ILightReactive
{
    void OnLightPulse(Vector2 pulseOrigin);
}

// Left click or E sends out a burst of light that costs glow.
// Every ILightReactive within the radius gets OnLightPulse called on it.
[RequireComponent(typeof(GlowMeter))]
public class LightPulse : MonoBehaviour
{
    [SerializeField] private float glowCost = 12f;
    [SerializeField] private float radius = 4f;
    [SerializeField] private float cooldown = 0.5f;

    [Header("Burst visual")]
    [SerializeField] private Color burstColor = new Color(1f, 0.85f, 0.45f, 1f);
    [SerializeField] private float burstDuration = 0.35f;

    private GlowMeter glow;
    private PlayerController player;
    private Light2D burstLight;
    private float cooldownLeft;
    private readonly Collider2D[] hits = new Collider2D[32];

    public float GlowCost { get => glowCost; set => glowCost = value; }
    public float Radius { get => radius; set => radius = value; }

    /// <summary>Raised when a pulse goes off (sound and particles listen).</summary>
    public event System.Action<Vector2> Pulsed;

    private void Awake()
    {
        glow = GetComponent<GlowMeter>();
        player = GetComponent<PlayerController>();

        // A second point light on a child object shows the burst expanding.
        GameObject burst = new GameObject("Pulse Burst Light");
        burst.transform.SetParent(transform, false);
        burstLight = burst.AddComponent<Light2D>();
        burstLight.lightType = Light2D.LightType.Point;
        burstLight.color = burstColor;
        burstLight.intensity = 0f;
        burstLight.pointLightInnerRadius = 0f;
        burstLight.pointLightOuterRadius = 0.1f;
        burstLight.enabled = false;
    }

    private void Update()
    {
        cooldownLeft -= Time.deltaTime;
        if (player != null && player.InputLocked)
        {
            return;
        }

        bool pressed = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                       || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        if (pressed)
        {
            TryPulse();
        }
    }

    public bool TryPulse()
    {
        if (cooldownLeft > 0f || !glow.TrySpend(glowCost))
        {
            return false;
        }
        cooldownLeft = cooldown;

        Vector2 origin = transform.position;
        Pulsed?.Invoke(origin);
        int count = Physics2D.OverlapCircle(origin, radius, ContactFilter2D.noFilter, hits);
        for (int i = 0; i < count; i++)
        {
            // GetComponents so one object can have several reactive scripts.
            foreach (ILightReactive reactive in hits[i].GetComponentsInParent<ILightReactive>())
            {
                reactive.OnLightPulse(origin);
            }
        }

        StopAllCoroutines();
        StartCoroutine(PlayBurst());
        return true;
    }

    private IEnumerator PlayBurst()
    {
        burstLight.enabled = true;
        float t = 0f;
        while (t < burstDuration)
        {
            t += Time.deltaTime;
            float k = t / burstDuration;
            burstLight.pointLightOuterRadius = Mathf.Lerp(0.5f, radius, k);
            burstLight.intensity = Mathf.Lerp(2.5f, 0f, k);
            yield return null;
        }
        burstLight.enabled = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.4f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
