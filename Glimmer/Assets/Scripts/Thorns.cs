using UnityEngine;

// A thorn bramble (Level 2). Touching it costs glow and bounces the firefly up and away,
// so you have to jump, hover, or dash over it.
[RequireComponent(typeof(Collider2D))]
public class Thorns : MonoBehaviour
{
    [SerializeField] private float damage = 15f;
    [SerializeField] private float bounceSpeed = 7f;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other) => Prick(other);

    private void OnTriggerStay2D(Collider2D other) => Prick(other);

    private void Prick(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        GlowMeter glow = other.GetComponentInParent<GlowMeter>();
        if (glow != null) glow.TakeDamage(damage); // GlowMeter has its own hit cooldown

        Rigidbody2D body = other.attachedRigidbody;
        if (body != null && body.linearVelocity.y < bounceSpeed * 0.5f)
        {
            float away = Mathf.Sign(other.transform.position.x - transform.position.x);
            if (away == 0f) away = 1f;
            body.linearVelocity = new Vector2(away * 3f, bounceSpeed);
        }
    }
}
