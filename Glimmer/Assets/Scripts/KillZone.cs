using UnityEngine;

// Put a wide trigger under pits. Falling in costs glow and sends you to the last checkpoint.
[RequireComponent(typeof(Collider2D))]
public class KillZone : MonoBehaviour
{
    [SerializeField] private float glowPenalty = 20f;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && LevelManager.Instance != null)
        {
            LevelManager.Instance.PlayerFell(glowPenalty);
        }
    }
}
