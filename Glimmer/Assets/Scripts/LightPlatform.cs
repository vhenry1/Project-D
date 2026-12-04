using UnityEngine;

// A platform made of light. It's faint and you fall through it until you pulse near it,
// then it turns solid for a few seconds before fading again.
[RequireComponent(typeof(Collider2D))]
public class LightPlatform : MonoBehaviour, ILightReactive
{
    [SerializeField] private float solidDuration = 4f;
    [Tooltip("Seconds before turning off when the platform starts blinking as a warning.")]
    [SerializeField] private float warningTime = 1f;
    [SerializeField] private float fadedAlpha = 0.18f;
    [Tooltip("Leave off for a platform that stays solid forever once lit.")]
    [SerializeField] private bool staysLit;

    private Collider2D platformCollider;
    private SpriteRenderer sprite;
    private float solidTimeLeft;
    private bool lit;

    private void Awake()
    {
        platformCollider = GetComponent<Collider2D>();
        platformCollider.isTrigger = false;
        sprite = GetComponentInChildren<SpriteRenderer>();
        SetSolid(false);
    }

    public void OnLightPulse(Vector2 pulseOrigin)
    {
        solidTimeLeft = solidDuration;
        if (staysLit)
        {
            lit = true;
        }
        SetSolid(true);
    }

    private void Update()
    {
        if (lit || solidTimeLeft <= 0f)
        {
            return;
        }

        solidTimeLeft -= Time.deltaTime;
        if (solidTimeLeft <= 0f)
        {
            SetSolid(false);
        }
        else if (solidTimeLeft < warningTime && sprite != null)
        {
            // Blink before disappearing.
            bool on = Mathf.Repeat(solidTimeLeft * 8f, 1f) > 0.5f;
            SetAlpha(on ? 1f : fadedAlpha);
        }
    }

    private void SetSolid(bool solid)
    {
        // Switch to a trigger instead of disabling, so the pulse can still find it.
        platformCollider.isTrigger = !solid;
        SetAlpha(solid ? 1f : fadedAlpha);
    }

    private void SetAlpha(float alpha)
    {
        if (sprite == null)
        {
            return;
        }
        Color c = sprite.color;
        c.a = alpha;
        sprite.color = c;
    }
}
