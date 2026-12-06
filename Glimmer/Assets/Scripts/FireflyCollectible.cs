using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// A lost firefly. It looks like a small copy of the player (same sprite and glow color),
// bobs gently in the air, and is rescued when the player touches it.
// LevelManager listens for Collected and ends the level once every firefly is rescued.
[RequireComponent(typeof(Collider2D))]
public class FireflyCollectible : MonoBehaviour
{
    [SerializeField] private string fireflyId;
    [Tooltip("How big the firefly is compared to the player.")]
    [SerializeField] private float sizeComparedToPlayer = 0.45f;
    [SerializeField] private float bobHeight = 0.25f;
    [SerializeField] private float bobSpeed = 2f;

    /// <summary>Raised when any firefly is rescued this run.</summary>
    public static event Action<FireflyCollectible> Collected;

    private bool collected;
    private Vector3 startPosition;
    private float bobOffset;
    private UnityEngine.Rendering.Universal.Light2D glowLight;
    private float baseIntensity;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        startPosition = transform.position;
        bobOffset = UnityEngine.Random.value * 10f; // so fireflies don't bob in sync
    }

    private void Start()
    {
        // In Start (not Awake) so it picks up the glow color LevelManager applies to the player.
        MatchPlayerLook();
    }

    /// <summary>
    /// Copies the player's sprite, color and light color at a smaller size, so the
    /// fireflies always match the player even if the player's art changes later.
    /// </summary>
    private void MatchPlayerLook()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            return;
        }

        SpriteRenderer playerSprite = player.GetComponent<SpriteRenderer>();
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (playerSprite != null && sprite != null)
        {
            sprite.sprite = playerSprite.sprite;
            sprite.color = playerSprite.color;
            sprite.sharedMaterial = playerSprite.sharedMaterial;
            transform.localScale = player.transform.localScale * sizeComparedToPlayer;

            // Flap the same wings as the player (see FireflyArt).
            FireflyAnimator playerWings = player.GetComponent<FireflyAnimator>();
            if (playerWings != null)
            {
                FireflyAnimator wings = GetComponent<FireflyAnimator>();
                if (wings == null) wings = gameObject.AddComponent<FireflyAnimator>();
                wings.Frames = playerWings.Frames;
            }
        }

        UnityEngine.Rendering.Universal.Light2D playerLight = player.GetComponent<UnityEngine.Rendering.Universal.Light2D>();
        glowLight = GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
        if (playerLight != null && glowLight != null)
        {
            glowLight.color = playerLight.color;
        }
        if (glowLight != null)
        {
            baseIntensity = glowLight.intensity;
        }
    }

    private void Update()
    {
        // Gentle floating and a soft pulse of light.
        float t = Time.time * bobSpeed + bobOffset;
        transform.position = startPosition + Vector3.up * Mathf.Sin(t) * bobHeight;
        if (glowLight != null)
        {
            glowLight.intensity = baseIntensity * (0.8f + 0.2f * Mathf.Sin(t * 1.7f));
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player"))
        {
            return;
        }

        collected = true;
        string id = string.IsNullOrWhiteSpace(fireflyId) ? gameObject.name : fireflyId;
        string scene = SceneManager.GetActiveScene().name;
        if (FireflyProgress.IsLevelScene(scene))
        {
            FireflyProgress.RecordFireflyFound(scene, id);
        }
        Collected?.Invoke(this);
        Destroy(gameObject);
    }
}
