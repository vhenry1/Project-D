using UnityEngine;

// The lantern at the end of a level. Touching it lights it and completes the level.
[RequireComponent(typeof(Collider2D))]
public class LevelGoal : MonoBehaviour
{
    private UnityEngine.Rendering.Universal.Light2D lanternLight;
    private bool reached;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        lanternLight = GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
        if (lanternLight != null) lanternLight.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (reached || !other.CompareTag("Player") || LevelManager.Instance == null)
        {
            return;
        }
        reached = true;
        if (lanternLight != null) lanternLight.enabled = true;
        LevelManager.Instance.Win();
    }
}
