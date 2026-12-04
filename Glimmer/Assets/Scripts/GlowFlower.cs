using UnityEngine;

// Touch a glowing flower to refill glow. The flower dims and slowly recharges,
// so the player can't stand on one forever.
[RequireComponent(typeof(Collider2D))]
public class GlowFlower : MonoBehaviour
{
    [SerializeField] private float refillAmount = 35f;
    [SerializeField] private float rechargeSeconds = 8f;
    [SerializeField] private Color fullColor = new Color(1f, 0.85f, 0.45f, 1f);
    [SerializeField] private Color emptyColor = new Color(0.4f, 0.4f, 0.4f, 1f);

    private SpriteRenderer sprite;
    private UnityEngine.Rendering.Universal.Light2D flowerLight;
    private float rechargeLeft;
    private float baseIntensity;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        sprite = GetComponentInChildren<SpriteRenderer>();
        flowerLight = GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
        if (flowerLight != null) baseIntensity = flowerLight.intensity;
        UpdateLook();
    }

    private void Update()
    {
        if (rechargeLeft > 0f)
        {
            rechargeLeft -= Time.deltaTime;
            UpdateLook();
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (rechargeLeft > 0f || !other.CompareTag("Player"))
        {
            return;
        }

        GlowMeter glow = other.GetComponentInParent<GlowMeter>();
        if (glow == null || glow.Glow >= glow.MaxGlow - 0.5f)
        {
            return; // don't waste the flower when already full
        }

        glow.Refill(refillAmount);
        rechargeLeft = rechargeSeconds;
        UpdateLook();
    }

    private void UpdateLook()
    {
        float ready = rechargeSeconds > 0f ? 1f - Mathf.Clamp01(rechargeLeft / rechargeSeconds) : 1f;
        if (sprite != null) sprite.color = Color.Lerp(emptyColor, fullColor, ready);
        if (flowerLight != null) flowerLight.intensity = baseIntensity * Mathf.Lerp(0.15f, 1f, ready);
    }
}
