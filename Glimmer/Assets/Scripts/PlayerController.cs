using UnityEngine;
using UnityEngine.InputSystem;

// Firefly movement: run, jump, hover, and dash.
// Jump feel uses coyote time (you can still jump a moment after walking off a ledge)
// and jump buffering (a jump pressed just before landing still happens).
// Technique reference: "Celeste & Forgiveness" by Maddy Thorson (coyote time / jump buffering).
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Run and jump")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpForce = 8.5f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("Hover (hold jump in the air)")]
    [SerializeField] private float hoverDuration = 1.2f;
    [Tooltip("Fastest the firefly can fall while hovering.")]
    [SerializeField] private float hoverFallSpeed = 0.6f;

    [Header("Dash (Shift)")]
    [SerializeField] private float dashSpeed = 13f;
    [SerializeField] private float dashDuration = 0.16f;
    [SerializeField] private float dashCooldown = 0.6f;

    private Rigidbody2D body;
    private Collider2D playerCollider;

    private float coyoteTimer;
    private float jumpBufferTimer;
    private float hoverTimeLeft;
    private float dashTimeLeft;
    private float dashCooldownLeft;
    private bool dashAvailable = true;   // refilled when touching the ground
    private float facing = 1f;
    private float savedGravity;

    /// <summary>Upgrades and the level manager can lock movement (pause, game over).</summary>
    public bool InputLocked { get; set; }

    public bool IsHovering { get; private set; }
    public bool IsDashing => dashTimeLeft > 0f;
    public float HoverDuration { get => hoverDuration; set => hoverDuration = value; }

    /// <summary>Raised on every jump and dash (sound and particles listen).</summary>
    public event System.Action Jumped;
    public event System.Action Dashed;
    /// <summary>-1 facing left, 1 facing right.</summary>
    public float Facing => facing;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        savedGravity = body.gravityScale;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || InputLocked)
        {
            return;
        }

        // Buffer the jump press so FixedUpdate can use it.
        if (keyboard.spaceKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
        {
            jumpBufferTimer = jumpBufferTime;
        }

        if ((keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame)
            && dashAvailable && dashCooldownLeft <= 0f)
        {
            StartDash();
        }
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Keyboard keyboard = Keyboard.current;
        bool grounded = IsGrounded();

        // Timers
        coyoteTimer = grounded ? coyoteTime : coyoteTimer - dt;
        jumpBufferTimer -= dt;
        dashCooldownLeft -= dt;
        if (grounded)
        {
            hoverTimeLeft = hoverDuration;
            dashAvailable = true;
        }

        // While dashing, keep a straight horizontal burst and ignore other input.
        if (dashTimeLeft > 0f)
        {
            dashTimeLeft -= dt;
            body.linearVelocity = new Vector2(facing * dashSpeed, 0f);
            if (dashTimeLeft <= 0f)
            {
                body.gravityScale = savedGravity;
            }
            return;
        }

        float horizontalMovement = 0f;
        bool jumpHeld = false;
        if (keyboard != null && !InputLocked)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontalMovement -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontalMovement += 1f;
            jumpHeld = keyboard.spaceKey.isPressed || keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed;
        }

        if (horizontalMovement != 0f)
        {
            facing = Mathf.Sign(horizontalMovement);
        }

        body.linearVelocity = new Vector2(horizontalMovement * moveSpeed, body.linearVelocity.y);

        // Jump: buffered press + (on ground or just left it).
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpForce);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            Jumped?.Invoke();
        }

        // Hover: holding jump while falling slows the fall until hover time runs out.
        IsHovering = !grounded && jumpHeld && body.linearVelocity.y < 0f && hoverTimeLeft > 0f;
        if (IsHovering)
        {
            hoverTimeLeft -= dt;
            body.linearVelocity = new Vector2(body.linearVelocity.x, Mathf.Max(body.linearVelocity.y, -hoverFallSpeed));
        }
    }

    private void StartDash()
    {
        dashTimeLeft = dashDuration;
        dashCooldownLeft = dashCooldown;
        dashAvailable = false;     // one air dash until you land again
        body.gravityScale = 0f;
        Dashed?.Invoke();
    }

    /// <summary>Moves the player to a point and clears momentum (checkpoints, pits).</summary>
    public void Teleport(Vector3 position)
    {
        dashTimeLeft = 0f;
        body.gravityScale = savedGravity;
        body.linearVelocity = Vector2.zero;
        transform.position = position;
    }

    private bool IsGrounded()
    {
        Bounds bounds = playerCollider.bounds;
        Vector2 rayOrigin = new Vector2(bounds.center.x, bounds.min.y + 0.05f);
        RaycastHit2D[] hits = Physics2D.RaycastAll(rayOrigin, Vector2.down, 0.2f);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider != playerCollider && !hit.collider.isTrigger && hit.normal.y > 0.5f)
            {
                return true;
            }
        }

        return false;
    }
}
