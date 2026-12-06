using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// A forest lantern that has gone out. Touch it or pulse light near it to light it again.
// Every lit lantern (and woken plant, and rescued firefly) brings color back to the level.
[RequireComponent(typeof(Collider2D))]
public class Lantern : MonoBehaviour, ILightReactive
{
    [SerializeField] private SpriteRenderer orb;
    [SerializeField] private Light2D glow;
    [SerializeField] private Color unlitColor = new Color(0.32f, 0.33f, 0.38f, 1f);
    [SerializeField] private Color litColor = new Color(1f, 0.84f, 0.5f, 1f);
    [SerializeField] private float litIntensity = 1.6f;
    [Tooltip("Faint glow while unlit, so it's still findable in the dark.")]
    [SerializeField] private float emberIntensity = 0.15f;
    [SerializeField] private float lightUpSeconds = 0.8f;

    /// <summary>Raised when any lantern is lit.</summary>
    public static event Action<Lantern> Lit;

    public bool IsLit { get; private set; }

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (orb != null) orb.color = unlitColor;
        if (glow != null) glow.intensity = emberIntensity;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) LightUp();
    }

    public void OnLightPulse(Vector2 pulseOrigin) => LightUp();

    public void LightUp()
    {
        if (IsLit)
        {
            return;
        }
        IsLit = true;
        StartCoroutine(FadeIn());
        Lit?.Invoke(this);
    }

    private IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < lightUpSeconds)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / lightUpSeconds);
            // Overshoot a little in the middle so it "flares" as it catches.
            float flare = 1f + 0.5f * Mathf.Sin(k * Mathf.PI);
            if (orb != null) orb.color = Color.Lerp(unlitColor, litColor, k);
            if (glow != null) glow.intensity = Mathf.Lerp(emberIntensity, litIntensity, k) * flare;
            yield return null;
        }
        if (glow != null) glow.intensity = litIntensity;
    }
}
