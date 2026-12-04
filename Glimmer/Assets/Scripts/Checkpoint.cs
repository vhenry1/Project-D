using UnityEngine;

// Touch a checkpoint lantern to set where you respawn after falling or retrying.
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private Color inactiveColor = new Color(0.45f, 0.45f, 0.5f, 1f);
    [SerializeField] private Color activeColor = new Color(1f, 0.82f, 0.4f, 1f);

    private SpriteRenderer sprite;
    private UnityEngine.Rendering.Universal.Light2D lanternLight;

    public bool IsActive { get; private set; }

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        sprite = GetComponentInChildren<SpriteRenderer>();
        lanternLight = GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
        SetActiveLook(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsActive || !other.CompareTag("Player") || LevelManager.Instance == null)
        {
            return;
        }
        LevelManager.Instance.SetCheckpoint(this);
    }

    /// <summary>Called by LevelManager so only the newest checkpoint is lit.</summary>
    public void SetActiveLook(bool active)
    {
        IsActive = active;
        if (sprite != null) sprite.color = active ? activeColor : inactiveColor;
        if (lanternLight != null) lanternLight.enabled = active;
    }

    public Vector3 RespawnPosition => transform.position + Vector3.up * 0.5f;
}
