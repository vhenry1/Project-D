using System;
using UnityEngine;

// A floating speck of pollen. Collect it by touching it; pollen collected in a level is
// added to your total when you finish the level and spent in the upgrade shop.
[RequireComponent(typeof(Collider2D))]
public class PollenPickup : MonoBehaviour
{
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 3f;

    /// <summary>Raised when any pollen is collected.</summary>
    public static event Action<PollenPickup> Collected;

    private Vector3 startPosition;
    private float offset;
    private bool collected;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        startPosition = transform.position;
        offset = startPosition.x * 0.7f; // neighbors bob in a little wave
    }

    private void Update()
    {
        transform.position = startPosition + Vector3.up * Mathf.Sin(Time.time * bobSpeed + offset) * bobHeight;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player"))
        {
            return;
        }
        collected = true;
        Collected?.Invoke(this);
        Destroy(gameObject);
    }
}
