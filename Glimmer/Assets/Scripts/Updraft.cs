using UnityEngine;

// A column of warm rising air (Level 3). Drift into it and it carries the firefly up;
// steer left or right to step out at the top.
[RequireComponent(typeof(Collider2D))]
public class Updraft : MonoBehaviour
{
    [SerializeField] private float liftSpeed = 5f;
    [Tooltip("How quickly the air brings you up to lift speed (units per second, per second).")]
    [SerializeField] private float acceleration = 35f;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        Rigidbody2D body = other.attachedRigidbody;
        if (body == null || body.gravityScale == 0f) return; // leave dashes alone
        Vector2 v = body.linearVelocity;
        if (v.y < liftSpeed)
        {
            v.y = Mathf.MoveTowards(v.y, liftSpeed, acceleration * Time.fixedDeltaTime);
            body.linearVelocity = v;
        }
    }
}
