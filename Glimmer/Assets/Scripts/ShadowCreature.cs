using UnityEngine;

// A shadow creature that patrols back and forth and drains glow on touch.
// A light pulse scares it: it flees away from the light and can't hurt you for a few seconds.
[RequireComponent(typeof(Collider2D))]
public class ShadowCreature : MonoBehaviour, ILightReactive
{
    [Header("Patrol")]
    [Tooltip("How far left/right of the start point it patrols.")]
    [SerializeField] private float patrolDistance = 3f;
    [SerializeField] private float patrolSpeed = 1.5f;
    [Tooltip("Chase the player when they get this close (0 = never chase).")]
    [SerializeField] private float chaseRange = 3.5f;
    [SerializeField] private float chaseSpeed = 2.4f;
    [Tooltip("Lets the creature float freely (true) or only move left/right (false).")]
    [SerializeField] private bool flying = true;

    [Header("Damage")]
    [SerializeField] private float damage = 20f;

    [Header("Fear of light")]
    [SerializeField] private float scaredSeconds = 3f;
    [SerializeField] private float fleeSpeed = 4f;

    private Vector3 startPosition;
    private float direction = 1f;
    private float scaredLeft;
    private Vector2 fleeDirection;
    private Transform player;
    private SpriteRenderer sprite;
    private Color baseColor = Color.white;

    private void Awake()
    {
        startPosition = transform.position;
        GetComponent<Collider2D>().isTrigger = true;
        sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) baseColor = sprite.color;
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) player = playerObject.transform;
    }

    private void Update()
    {
        Vector3 position = transform.position;

        if (scaredLeft > 0f)
        {
            scaredLeft -= Time.deltaTime;
            position += (Vector3)(fleeDirection * fleeSpeed * Time.deltaTime);
            SetFaded(true);
        }
        else
        {
            SetFaded(false);
            bool chasing = player != null && chaseRange > 0f
                           && Vector2.Distance(player.position, position) < chaseRange
                           && Mathf.Abs(player.position.x - startPosition.x) < patrolDistance + chaseRange;
            if (chasing)
            {
                Vector3 target = flying ? player.position : new Vector3(player.position.x, position.y, position.z);
                position = Vector3.MoveTowards(position, target, chaseSpeed * Time.deltaTime);
            }
            else
            {
                // Patrol between startPosition +- patrolDistance, drifting back home first.
                Vector3 home = new Vector3(position.x, startPosition.y, position.z);
                if (flying) position = Vector3.MoveTowards(position, home, patrolSpeed * Time.deltaTime);
                position.x += direction * patrolSpeed * Time.deltaTime;
                if (position.x > startPosition.x + patrolDistance) direction = -1f;
                if (position.x < startPosition.x - patrolDistance) direction = 1f;
            }
        }

        transform.position = position;
        if (sprite != null) sprite.flipX = direction < 0f;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (scaredLeft > 0f || !other.CompareTag("Player"))
        {
            return;
        }
        GlowMeter glow = other.GetComponentInParent<GlowMeter>();
        if (glow != null) glow.TakeDamage(damage); // GlowMeter has its own hit cooldown
    }

    public void OnLightPulse(Vector2 pulseOrigin)
    {
        scaredLeft = scaredSeconds;
        fleeDirection = ((Vector2)transform.position - pulseOrigin).normalized;
        if (fleeDirection == Vector2.zero) fleeDirection = Vector2.right;
        if (!flying) fleeDirection = new Vector2(Mathf.Sign(fleeDirection.x), 0f);
        direction = Mathf.Sign(fleeDirection.x);
    }

    private void SetFaded(bool faded)
    {
        if (sprite == null) return;
        Color c = baseColor;
        c.a = faded ? baseColor.a * 0.35f : baseColor.a;
        sprite.color = c;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? startPosition : transform.position;
        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(center + Vector3.left * patrolDistance, center + Vector3.right * patrolDistance);
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, chaseRange);
    }
}
