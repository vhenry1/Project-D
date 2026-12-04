using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class FireflyCollectible : MonoBehaviour
{
    [SerializeField] private string fireflyId;

    private bool collected;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player"))
        {
            return;
        }

        collected = true;
        string id = string.IsNullOrWhiteSpace(fireflyId) ? gameObject.name : fireflyId;
        FireflyProgress.RecordFireflyFound(SceneManager.GetActiveScene().name, id);
        Destroy(gameObject);
    }
}
