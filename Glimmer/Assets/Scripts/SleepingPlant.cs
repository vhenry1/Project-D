using System;
using System.Collections;
using UnityEngine;

// A closed plant that blocks the path. Pulse light near it and it wakes up:
// it stops blocking, grows/brightens, and (optionally) turns into a platform you can stand on.
public class SleepingPlant : MonoBehaviour, ILightReactive
{
    [Tooltip("Collider that blocks the path while asleep (disabled when the plant wakes).")]
    [SerializeField] private Collider2D blockingCollider;
    [Tooltip("Optional collider that turns on when awake, e.g. a leaf to stand on.")]
    [SerializeField] private Collider2D awakeCollider;
    [SerializeField] private Color sleepingColor = new Color(0.35f, 0.38f, 0.42f, 1f);
    [SerializeField] private Color awakeColor = new Color(0.55f, 1f, 0.7f, 1f);
    [SerializeField] private Vector3 awakeScale = new Vector3(1.2f, 1.2f, 1f);
    [SerializeField] private float wakeTime = 0.6f;
    [Tooltip("Optional particle effect played when the plant wakes.")]
    [SerializeField] private ParticleSystem wakeParticles;

    private SpriteRenderer sprite;

    /// <summary>Raised when any sleeping plant wakes up.</summary>
    public static event Action<SleepingPlant> Woke;

    public bool IsAwake { get; private set; }

    private void Awake()
    {
        sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) sprite.color = sleepingColor;
        if (blockingCollider != null) blockingCollider.enabled = true;
        if (awakeCollider != null) awakeCollider.enabled = false;
    }

    public void OnLightPulse(Vector2 pulseOrigin)
    {
        if (IsAwake)
        {
            return;
        }
        IsAwake = true;
        if (blockingCollider != null) blockingCollider.enabled = false;
        if (awakeCollider != null) awakeCollider.enabled = true;
        if (wakeParticles != null) wakeParticles.Play();
        Woke?.Invoke(this);
        StartCoroutine(Bloom());
    }

    private IEnumerator Bloom()
    {
        Vector3 startScale = transform.localScale;
        Vector3 endScale = Vector3.Scale(startScale, awakeScale);
        float t = 0f;
        while (t < wakeTime)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / wakeTime);
            transform.localScale = Vector3.Lerp(startScale, endScale, k);
            if (sprite != null) sprite.color = Color.Lerp(sleepingColor, awakeColor, k);
            yield return null;
        }
    }
}
